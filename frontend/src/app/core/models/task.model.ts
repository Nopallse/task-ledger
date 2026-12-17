export type TaskStatus = 'PENDING' | 'IN_PROGRESS' | 'DONE';

export interface TaskItem {
  id: number;
  title: string;
  description: string | null;
  status: TaskStatus;
  createdAt: string;
  updatedAt: string;
}

export interface CreateTaskPayload {
  title: string;
  description?: string | null;
  status?: TaskStatus;
}

export interface UpdateTaskPayload {
  title: string;
  description?: string | null;
  status: TaskStatus;
}

export interface TaskHistoryEntry {
  id: number;
  taskId: number;
  action: 'CREATED' | 'UPDATED' | 'STATUS_CHANGED' | 'DELETED';
  oldTitle: string | null;
  newTitle: string | null;
  oldStatus: TaskStatus | null;
  newStatus: TaskStatus | null;
  details: string | null;
  changedAt: string;
}

export const TASK_STATUS_LABELS: Record<TaskStatus, string> = {
  PENDING: 'Pending',
  IN_PROGRESS: 'In progress',
  DONE: 'Done',
};
