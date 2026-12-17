import { Component, HostListener, OnInit, inject, input, output } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TaskItem, TaskStatus } from '../../core/models/task.model';

export interface TaskFormValue {
  title: string;
  description: string | null;
  status: TaskStatus;
}

@Component({
  selector: 'app-task-modal',
  imports: [ReactiveFormsModule],
  template: `
    <div class="backdrop" (click)="close.emit()">
      <div
        class="dialog"
        role="dialog"
        aria-modal="true"
        [attr.aria-labelledby]="'task-modal-title'"
        (click)="$event.stopPropagation()"
      >
        <header class="dialog-header">
          <h2 id="task-modal-title">{{ task() ? 'Edit task' : 'Create task' }}</h2>
          <button type="button" class="btn-icon" aria-label="Close dialog" (click)="close.emit()">
            &times;
          </button>
        </header>

        <form [formGroup]="form" (ngSubmit)="onSubmit()" novalidate>
          <div class="field">
            <label for="task-title">Title</label>
            <input
              id="task-title"
              type="text"
              formControlName="title"
              placeholder="What needs to get done?"
              maxlength="200"
            />
            @if (form.controls.title.touched && form.controls.title.invalid) {
              <span class="field-error">Title is required (max 200 characters).</span>
            }
          </div>

          <div class="field">
            <label for="task-description">Description</label>
            <textarea
              id="task-description"
              rows="4"
              formControlName="description"
              placeholder="Add context, links, or acceptance criteria (optional)"
              maxlength="2000"
            ></textarea>
          </div>

          <div class="field">
            <label for="task-status">Status</label>
            <select id="task-status" formControlName="status">
              <option value="PENDING">Pending</option>
              <option value="IN_PROGRESS">In progress</option>
              <option value="DONE">Done</option>
            </select>
          </div>

          <footer class="dialog-actions">
            <button type="button" class="btn-secondary" (click)="close.emit()" [disabled]="saving()">
              Cancel
            </button>
            <button type="submit" class="btn-primary" [disabled]="saving()">
              @if (saving()) {
                Saving...
              } @else {
                {{ task() ? 'Save changes' : 'Create task' }}
              }
            </button>
          </footer>
        </form>
      </div>
    </div>
  `,
  styles: `
    .backdrop {
      position: fixed;
      inset: 0;
      z-index: 40;
      background: rgba(20, 27, 36, 0.45);
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 20px;
      animation: fadeIn 140ms ease-out;
    }

    .dialog {
      width: 100%;
      max-width: 500px;
      background: var(--bg-surface);
      border: 1px solid var(--border-subtle);
      border-radius: var(--radius-lg);
      box-shadow: var(--shadow-lg);
      padding: 24px;
      animation: modalRise 180ms cubic-bezier(0.2, 0.8, 0.2, 1);
    }

    .dialog-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      margin-bottom: 20px;
    }

    .dialog-header h2 {
      margin: 0;
      font-size: 1.2rem;
      letter-spacing: -0.02em;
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
    }

    .btn-icon:hover {
      background: var(--bg-subtle);
      color: var(--ink-primary);
    }

    .field {
      display: flex;
      flex-direction: column;
      gap: 6px;
      margin-bottom: 16px;
    }

    .field label {
      font-size: 0.88rem;
      font-weight: 600;
    }

    .field input,
    .field textarea,
    .field select {
      width: 100%;
      padding: 10px 12px;
      border: 1px solid var(--border-strong);
      border-radius: var(--radius-sm);
      background: var(--bg-surface);
    }

    .field textarea {
      resize: vertical;
      min-height: 96px;
    }

    .field-error {
      font-size: 0.82rem;
      color: var(--danger-fg);
    }

    .dialog-actions {
      display: flex;
      justify-content: flex-end;
      gap: 10px;
      margin-top: 22px;
    }

    .btn-secondary {
      padding: 9px 16px;
      border: 1px solid var(--border-strong);
      border-radius: var(--radius-sm);
      background: var(--bg-surface);
      font-weight: 600;
      color: var(--ink-primary);
    }

    .btn-secondary:hover:not(:disabled) {
      background: var(--bg-subtle);
    }

    .btn-primary {
      padding: 9px 18px;
      border: none;
      border-radius: var(--radius-sm);
      background: var(--accent-primary);
      color: #ffffff;
      font-weight: 600;
    }

    .btn-primary:hover:not(:disabled) {
      background: var(--accent-primary-hover);
    }

    button:disabled {
      opacity: 0.65;
      cursor: not-allowed;
    }
  `,
})
export class TaskModalComponent implements OnInit {
  private readonly fb = inject(FormBuilder);

  readonly task = input<TaskItem | null>(null);
  readonly saving = input(false);
  readonly close = output<void>();
  readonly save = output<TaskFormValue>();

  readonly form = this.fb.nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(200)]],
    description: [''],
    status: ['PENDING' as TaskStatus, [Validators.required]],
  });

  ngOnInit(): void {
    const existing = this.task();
    if (existing) {
      this.form.patchValue({
        title: existing.title,
        description: existing.description ?? '',
        status: existing.status,
      });
    }
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (!this.saving()) {
      this.close.emit();
    }
  }

  onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.save.emit({
      title: raw.title.trim(),
      description: raw.description.trim() ? raw.description.trim() : null,
      status: raw.status,
    });
  }
}
