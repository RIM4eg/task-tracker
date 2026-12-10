import { useState } from 'react';
import {
  Alert, Box, Button, Card, CardActionArea, CardContent, Chip, CircularProgress, Paper, Stack, Typography,
} from '@mui/material';
import { useQueryClient } from '@tanstack/react-query';
import {
  getListProjectTasksQueryKey, useListProjectTasks, useListProjectUsers, useUpdateTask,
} from '../api/generated/tracker';
import type { ProjectTaskStatus, TaskDto } from '../api/generated/models';
import { errorMessage } from '../api/errors';
import { TaskDialog } from './TaskDialog';
import { formatDeadline, taskStatuses } from './taskStatus';

type DialogState = { mode: 'create' } | { mode: 'edit'; task: TaskDto } | null;

/** Shows a project's tasks as a board grouped by status; dragging a card to another column changes its status. */
export function ProjectTasks({ projectId }: { projectId: string }) {
  const queryClient = useQueryClient();
  const tasks = useListProjectTasks(projectId);
  const members = useListProjectUsers(projectId);
  const [dialog, setDialog] = useState<DialogState>(null);
  const [draggedTaskId, setDraggedTaskId] = useState<string | null>(null);
  const [dropTarget, setDropTarget] = useState<ProjectTaskStatus | null>(null);
  const updateTask = useUpdateTask({ mutation: { onSettled: () => queryClient.invalidateQueries() } });

  const memberNames = new Map(members.data?.map(user => [user.id, user.displayName]));

  function moveTask(taskId: string, status: ProjectTaskStatus) {
    const task = tasks.data?.find(item => item.id === taskId);
    if (!task || task.status === status) return;

    // Move the card right away; the refetch after the request puts it back if the update fails.
    queryClient.setQueryData<TaskDto[]>(
      getListProjectTasksQueryKey(projectId),
      current => current?.map(item => (item.id === taskId ? { ...item, status } : item)),
    );
    const { title, description, assigneeId, deadline } = task;
    updateTask.mutate({ id: taskId, data: { title, description, status, assigneeId, deadline } });
  }

  function endDrag() {
    setDraggedTaskId(null);
    setDropTarget(null);
  }

  return (
    <Box component="section" aria-labelledby="project-tasks-title">
      <Stack direction="row" justifyContent="space-between" alignItems="center" sx={{ mb: 2 }}>
        <Typography id="project-tasks-title" variant="h6" component="h3">Tasks</Typography>
        <Button variant="outlined" onClick={() => setDialog({ mode: 'create' })}>New task</Button>
      </Stack>
      {tasks.isPending && <CircularProgress size={24} aria-label="Loading tasks" />}
      {tasks.isError && <Alert severity="error">Could not load tasks. {errorMessage(tasks.error)}</Alert>}
      {updateTask.isError && <Alert severity="error" sx={{ mb: 2 }}>{errorMessage(updateTask.error)}</Alert>}

      {tasks.data && (
        <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', md: 'repeat(3, minmax(0, 1fr))' } }}>
          {taskStatuses.map(({ value, label, color }) => {
            const cards = tasks.data.filter(task => task.status === value);
            return (
              <Paper
                key={value}
                component="section"
                aria-label={label}
                variant="outlined"
                onDragOver={event => {
                  if (!draggedTaskId) return;
                  event.preventDefault();
                  event.dataTransfer.dropEffect = 'move';
                  setDropTarget(value);
                }}
                onDragLeave={event => {
                  if (!event.currentTarget.contains(event.relatedTarget as Node | null)) setDropTarget(null);
                }}
                onDrop={event => {
                  event.preventDefault();
                  if (draggedTaskId) moveTask(draggedTaskId, value);
                  endDrag();
                }}
                sx={{
                  p: 1.5,
                  bgcolor: dropTarget === value ? '#d7e4dd' : '#eaf0ed',
                  borderTop: `3px solid ${color}`,
                  transition: 'background-color 120ms',
                }}
              >
                <Stack direction="row" gap={1} alignItems="center" sx={{ mb: 1.5 }}>
                  <Typography variant="subtitle1" component="h4" fontWeight={650}>{label}</Typography>
                  <Chip label={cards.length} size="small" />
                </Stack>
                <Stack spacing={1.5}>
                  {cards.length === 0 && <Typography variant="body2" color="text.secondary">No tasks</Typography>}
                  {cards.map(task => (
                    <Card
                      key={task.id}
                      variant="outlined"
                      draggable
                      onDragStart={event => {
                        event.dataTransfer.effectAllowed = 'move';
                        event.dataTransfer.setData('text/plain', task.id);
                        setDraggedTaskId(task.id);
                      }}
                      onDragEnd={endDrag}
                      sx={{ cursor: 'grab', opacity: draggedTaskId === task.id ? 0.5 : 1 }}
                    >
                      <CardActionArea onClick={() => setDialog({ mode: 'edit', task })}>
                        <CardContent>
                          <Typography variant="subtitle2" component="h5" sx={{ overflowWrap: 'anywhere' }}>
                            {task.title}
                          </Typography>
                          <Typography variant="body2" color="text.secondary">
                            {task.assigneeId ? memberNames.get(task.assigneeId) ?? 'Assigned' : 'Unassigned'}
                          </Typography>
                          <Typography variant="body2" color="text.secondary">
                            {task.deadline ? `Due ${formatDeadline(task.deadline)}` : 'No deadline'}
                          </Typography>
                        </CardContent>
                      </CardActionArea>
                    </Card>
                  ))}
                </Stack>
              </Paper>
            );
          })}
        </Box>
      )}

      {dialog && (
        <TaskDialog
          projectId={projectId}
          members={members.data ?? []}
          task={dialog.mode === 'edit' ? dialog.task : undefined}
          onClose={() => setDialog(null)}
        />
      )}
    </Box>
  );
}
