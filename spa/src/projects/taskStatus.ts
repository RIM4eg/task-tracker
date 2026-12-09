import { ProjectTaskStatus } from '../api/generated/models';

export const taskStatuses: { value: ProjectTaskStatus; label: string; color: string }[] = [
  { value: ProjectTaskStatus.Todo, label: 'To do', color: '#6b827e' },
  { value: ProjectTaskStatus.InProgress, label: 'In progress', color: '#b46522' },
  { value: ProjectTaskStatus.Done, label: 'Done', color: '#287357' },
];

/** Formats an API date (YYYY-MM-DD) without shifting it to the local time zone. */
export function formatDeadline(value: string) {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(value));
}
