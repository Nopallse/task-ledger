import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthService } from '../../core/services/auth.service';
import { TaskService } from '../../core/services/task.service';
import {
  TASK_STATUS_LABELS,
  TaskHistoryEntry,
  TaskItem,
  TaskStatus,
} from '../../core/models/task.model';
import { TaskFormValue, TaskModalComponent } from './task-modal.component';
import { TaskHistoryDrawerComponent } from './task-history-drawer.component';

type StatusFilter = 'ALL' | TaskStatus;

@Component({
  selector: 'app-tasks-page',
  imports: [DatePipe, TaskModalComponent, TaskHistoryDrawerComponent],
  templateUrl: './tasks-page.component.html',
  styleUrl: './tasks-page.component.css',
})
export class TasksPageComponent implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly taskService = inject(TaskService);

  readonly user = this.authService.user;

  readonly allTasks = signal<TaskItem[]>([]);
  readonly visibleTasks = signal<TaskItem[]>([]);
  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);
  readonly toastMessage = signal<string | null>(null);

  readonly activeFilter = signal<StatusFilter>('ALL');
  readonly searchQuery = signal('');

  readonly modalOpen = signal(false);
  readonly editingTask = signal<TaskItem | null>(null);
  readonly savingTask = signal(false);

  readonly confirmDeleteId = signal<number | null>(null);
  readonly deletingId = signal<number | null>(null);
  readonly highlightedTaskId = signal<number | null>(null);

  readonly historyTask = signal<TaskItem | null>(null);
  readonly historyEntries = signal<TaskHistoryEntry[]>([]);
  readonly historyLoading = signal(false);

  private searchTimer: ReturnType<typeof setTimeout> | null = null;
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  readonly counts = computed(() => {
    const items = this.allTasks();
    return {
      ALL: items.length,
      PENDING: items.filter((t) => t.status === 'PENDING').length,
      IN_PROGRESS: items.filter((t) => t.status === 'IN_PROGRESS').length,
      DONE: items.filter((t) => t.status === 'DONE').length,
    };
  });

  readonly filterTabs: { value: StatusFilter; label: string }[] = [
    { value: 'ALL', label: 'All' },
    { value: 'PENDING', label: 'Pending' },
    { value: 'IN_PROGRESS', label: 'In progress' },
    { value: 'DONE', label: 'Done' },
  ];

  ngOnInit(): void {
    this.loadTasks(true);
  }

  statusLabel(status: TaskStatus): string {
    return TASK_STATUS_LABELS[status] ?? status;
  }

  selectFilter(filter: StatusFilter): void {
    if (this.activeFilter() === filter) return;
    this.activeFilter.set(filter);
    this.loadFilteredTasks();
  }

  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchQuery.set(value);

    if (this.searchTimer) {
      clearTimeout(this.searchTimer);
    }
    this.searchTimer = setTimeout(() => {
      this.loadFilteredTasks();
    }, 220);
  }

  clearFilters(): void {
    this.activeFilter.set('ALL');
    this.searchQuery.set('');
    this.loadFilteredTasks();
  }

  openCreateModal(): void {
    this.editingTask.set(null);
    this.modalOpen.set(true);
  }

  openEditModal(task: TaskItem): void {
    this.editingTask.set(task);
    this.modalOpen.set(true);
  }

  closeModal(): void {
    if (!this.savingTask()) {
      this.modalOpen.set(false);
      this.editingTask.set(null);
    }
  }

  saveTask(formValue: TaskFormValue): void {
    this.savingTask.set(true);
    this.errorMessage.set(null);

    const existing = this.editingTask();
    if (existing) {
      this.taskService.updateTask(existing.id, formValue).subscribe({
        next: (updated) => {
          this.savingTask.set(false);
          this.modalOpen.set(false);
          this.editingTask.set(null);
          this.syncUpdatedTask(updated);
          this.pulseTask(updated.id);
          this.showToast('Changes saved.');
        },
        error: (err: HttpErrorResponse) => {
          this.savingTask.set(false);
          this.errorMessage.set(this.extractError(err, 'Could not update the task.'));
        },
      });
    } else {
      this.taskService.createTask(formValue).subscribe({
        next: (created) => {
          this.savingTask.set(false);
          this.modalOpen.set(false);
          this.allTasks.update((items) => [created, ...items]);
          this.loadFilteredTasks();
          this.pulseTask(created.id);
          this.showToast('Task created.');
        },
        error: (err: HttpErrorResponse) => {
          this.savingTask.set(false);
          this.errorMessage.set(this.extractError(err, 'Could not create the task.'));
        },
      });
    }
  }

  onInlineStatusChange(task: TaskItem, event: Event): void {
    const nextStatus = (event.target as HTMLSelectElement).value as TaskStatus;
    if (nextStatus === task.status) return;

    this.errorMessage.set(null);
    this.taskService
      .updateTask(task.id, {
        title: task.title,
        description: task.description,
        status: nextStatus,
      })
      .subscribe({
        next: (updated) => {
          this.syncUpdatedTask(updated);
          this.pulseTask(updated.id);
          this.showToast(`Moved to ${this.statusLabel(updated.status)}.`);
        },
        error: (err: HttpErrorResponse) => {
          this.errorMessage.set(this.extractError(err, 'Could not update task status.'));
          this.loadTasks(false);
        },
      });
  }

  requestDelete(taskId: number): void {
    this.confirmDeleteId.set(taskId);
  }

  cancelDelete(): void {
    this.confirmDeleteId.set(null);
  }

  confirmDelete(taskId: number): void {
    this.deletingId.set(taskId);
    this.errorMessage.set(null);

    this.taskService.deleteTask(taskId).subscribe({
      next: () => {
        this.confirmDeleteId.set(null);
        this.deletingId.set(null);
        this.allTasks.update((items) => items.filter((t) => t.id !== taskId));
        this.visibleTasks.update((items) => items.filter((t) => t.id !== taskId));
        this.showToast('Task deleted.');
      },
      error: (err: HttpErrorResponse) => {
        this.deletingId.set(null);
        this.errorMessage.set(this.extractError(err, 'Could not delete the task.'));
      },
    });
  }

  openHistory(task: TaskItem): void {
    this.historyTask.set(task);
    this.historyEntries.set([]);
    this.historyLoading.set(true);

    this.taskService.getTaskHistory(task.id).subscribe({
      next: (entries) => {
        this.historyEntries.set(entries);
        this.historyLoading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.historyLoading.set(false);
        this.errorMessage.set(this.extractError(err, 'Could not load task history.'));
      },
    });
  }

  closeHistory(): void {
    this.historyTask.set(null);
    this.historyEntries.set([]);
  }

  logout(): void {
    this.authService.logout();
  }

  private loadTasks(showSpinner: boolean): void {
    if (showSpinner) {
      this.loading.set(true);
    }
    this.errorMessage.set(null);

    this.taskService.getTasks().subscribe({
      next: (items) => {
        this.allTasks.set(items);
        if (this.activeFilter() === 'ALL' && !this.searchQuery().trim()) {
          this.visibleTasks.set(items);
          this.loading.set(false);
        } else {
          this.loadFilteredTasks();
        }
      },
      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        this.errorMessage.set(this.extractError(err, 'Could not load tasks from the server.'));
      },
    });
  }

  private loadFilteredTasks(): void {
    this.taskService.getTasks(this.activeFilter(), this.searchQuery()).subscribe({
      next: (items) => {
        this.visibleTasks.set(items);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        this.errorMessage.set(this.extractError(err, 'Could not filter tasks.'));
      },
    });
  }

  private syncUpdatedTask(updated: TaskItem): void {
    this.allTasks.update((items) =>
      items.map((item) => (item.id === updated.id ? updated : item))
    );

    const active = this.activeFilter();
    const query = this.searchQuery().trim().toLowerCase();
    const matchesStatus = active === 'ALL' || updated.status === active;
    const matchesSearch =
      !query ||
      updated.title.toLowerCase().includes(query) ||
      (updated.description ?? '').toLowerCase().includes(query);

    this.visibleTasks.update((items) => {
      if (!matchesStatus || !matchesSearch) {
        return items.filter((item) => item.id !== updated.id);
      }
      const exists = items.some((item) => item.id === updated.id);
      if (exists) {
        return items.map((item) => (item.id === updated.id ? updated : item));
      }
      return [updated, ...items];
    });
  }

  private pulseTask(taskId: number): void {
    this.highlightedTaskId.set(taskId);
    setTimeout(() => {
      if (this.highlightedTaskId() === taskId) {
        this.highlightedTaskId.set(null);
      }
    }, 900);
  }

  private showToast(message: string): void {
    this.toastMessage.set(message);
    if (this.toastTimer) {
      clearTimeout(this.toastTimer);
    }
    this.toastTimer = setTimeout(() => {
      this.toastMessage.set(null);
    }, 2800);
  }

  private extractError(err: HttpErrorResponse, fallback: string): string {
    if (err.status === 0) {
      return 'Cannot reach the API server. Make sure the .NET backend is running.';
    }
    return err.error?.detail || err.error?.title || fallback;
  }
}
