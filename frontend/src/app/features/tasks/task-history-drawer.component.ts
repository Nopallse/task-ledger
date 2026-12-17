import { Component, HostListener, input, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { TASK_STATUS_LABELS, TaskHistoryEntry, TaskItem, TaskStatus } from '../../core/models/task.model';

@Component({
  selector: 'app-task-history-drawer',
  imports: [DatePipe],
  template: `
    <div class="drawer-backdrop" (click)="close.emit()">
      <aside
        class="drawer"
        role="dialog"
        aria-modal="true"
        aria-labelledby="history-drawer-title"
        (click)="$event.stopPropagation()"
      >
        <header class="drawer-header">
          <div>
            <h2 id="history-drawer-title">Task history</h2>
            <p class="drawer-subtitle">{{ task().title }}</p>
          </div>
          <button type="button" class="btn-icon" aria-label="Close history" (click)="close.emit()">
            &times;
          </button>
        </header>

        <div class="drawer-body">
          @if (loading()) {
            <p class="state-note">Loading audit log...</p>
          } @else if (entries().length === 0) {
            <p class="state-note">No history recorded for this task yet.</p>
          } @else {
            <ol class="timeline">
              @for (entry of entries(); track entry.id) {
                <li class="timeline-item">
                  <div class="timeline-dot" [attr.data-action]="entry.action"></div>
                  <div class="timeline-content">
                    <div class="timeline-top">
                      <span class="action-label">{{ formatAction(entry.action) }}</span>
                      <time class="entry-time">{{ entry.changedAt | date: 'MMM d, y, HH:mm' }}</time>
                    </div>
                    @if (entry.details) {
                      <p class="entry-details">{{ entry.details }}</p>
                    }
                    @if (entry.oldStatus && entry.newStatus && entry.oldStatus !== entry.newStatus) {
                      <div class="status-diff">
                        <span class="chip" [attr.data-status]="entry.oldStatus">
                          {{ statusLabel(entry.oldStatus) }}
                        </span>
                        <span class="diff-sep">to</span>
                        <span class="chip" [attr.data-status]="entry.newStatus">
                          {{ statusLabel(entry.newStatus) }}
                        </span>
                      </div>
                    }
                  </div>
                </li>
              }
            </ol>
          }
        </div>
      </aside>
    </div>
  `,
  styles: `
    .drawer-backdrop {
      position: fixed;
      inset: 0;
      z-index: 40;
      background: rgba(20, 27, 36, 0.4);
      display: flex;
      justify-content: flex-end;
      animation: fadeIn 140ms ease-out;
    }

    .drawer {
      width: 100%;
      max-width: 440px;
      height: 100%;
      background: var(--bg-surface);
      border-left: 1px solid var(--border-subtle);
      box-shadow: var(--shadow-lg);
      display: flex;
      flex-direction: column;
      animation: drawerSlide 200ms cubic-bezier(0.2, 0.8, 0.2, 1);
    }

    .drawer-header {
      padding: 22px 24px;
      border-bottom: 1px solid var(--border-subtle);
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 16px;
    }

    .drawer-header h2 {
      margin: 0 0 4px;
      font-size: 1.15rem;
      letter-spacing: -0.02em;
    }

    .drawer-subtitle {
      margin: 0;
      color: var(--ink-secondary);
      font-size: 0.9rem;
    }

    .btn-icon {
      border: none;
      background: transparent;
      width: 32px;
      height: 32px;
      border-radius: var(--radius-sm);
      font-size: 1.4rem;
      line-height: 1;
      color: var(--ink-secondary);
      flex-shrink: 0;
    }

    .btn-icon:hover {
      background: var(--bg-subtle);
      color: var(--ink-primary);
    }

    .drawer-body {
      padding: 20px 24px;
      overflow-y: auto;
      flex: 1;
    }

    .state-note {
      color: var(--ink-secondary);
      margin: 0;
    }

    .timeline {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-direction: column;
      gap: 18px;
    }

    .timeline-item {
      display: grid;
      grid-template-columns: 12px 1fr;
      gap: 12px;
      align-items: start;
    }

    .timeline-dot {
      width: 10px;
      height: 10px;
      border-radius: 50%;
      margin-top: 6px;
      background: var(--accent-primary);
    }

    .timeline-dot[data-action='CREATED'] {
      background: var(--status-done-fg);
    }

    .timeline-dot[data-action='STATUS_CHANGED'] {
      background: var(--accent-primary);
    }

    .timeline-content {
      padding-bottom: 16px;
      border-bottom: 1px solid var(--border-subtle);
    }

    .timeline-item:last-child .timeline-content {
      border-bottom: none;
    }

    .timeline-top {
      display: flex;
      justify-content: space-between;
      align-items: baseline;
      gap: 12px;
      margin-bottom: 4px;
    }

    .action-label {
      font-weight: 600;
      font-size: 0.92rem;
    }

    .entry-time {
      font-size: 0.8rem;
      color: var(--ink-muted);
      white-space: nowrap;
    }

    .entry-details {
      margin: 0 0 8px;
      font-size: 0.88rem;
      color: var(--ink-secondary);
    }

    .status-diff {
      display: flex;
      align-items: center;
      gap: 8px;
      flex-wrap: wrap;
    }

    .diff-sep {
      font-size: 0.8rem;
      color: var(--ink-muted);
    }

    .chip {
      display: inline-block;
      padding: 2px 8px;
      border-radius: 999px;
      font-size: 0.78rem;
      font-weight: 600;
    }

    .chip[data-status='PENDING'] {
      background: var(--status-pending-bg);
      color: var(--status-pending-fg);
    }

    .chip[data-status='IN_PROGRESS'] {
      background: var(--status-progress-bg);
      color: var(--status-progress-fg);
    }

    .chip[data-status='DONE'] {
      background: var(--status-done-bg);
      color: var(--status-done-fg);
    }
  `,
})
export class TaskHistoryDrawerComponent {
  readonly task = input.required<TaskItem>();
  readonly entries = input<TaskHistoryEntry[]>([]);
  readonly loading = input(false);
  readonly close = output<void>();

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.close.emit();
  }

  statusLabel(status: TaskStatus): string {
    return TASK_STATUS_LABELS[status] ?? status;
  }

  formatAction(action: TaskHistoryEntry['action']): string {
    switch (action) {
      case 'CREATED':
        return 'Task created';
      case 'STATUS_CHANGED':
        return 'Status changed';
      case 'UPDATED':
        return 'Task updated';
      case 'DELETED':
        return 'Task deleted';
    }
  }
}
