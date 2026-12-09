import { useState } from 'react';
import {
  Alert, Box, Button, Card, CardActionArea, CardContent, Chip, CircularProgress, MenuItem, Paper, Stack, TextField,
  Typography,
} from '@mui/material';
import { useQueryClient } from '@tanstack/react-query';
import { useListProjectTasks, useListProjectUsers, useUpdateTask } from '../api/generated/tracker';
import type { ProjectTaskStatus, TaskDto } from '../api/generated/models';
import { errorMessage } from '../api/errors';
import { TaskDialog } from './TaskDialog';
import { formatDeadline, taskStatuses } from './taskStatus';

type DialogState = { mode: 'create' } | { mode: 'edit'; task: TaskDto } | null;

/** Shows a project's tasks as a board grouped by status, with quick status changes. */
export function ProjectTasks({ projectId }: { projectId: string }) {
  const queryClient = useQueryClient();
  const tasks = useListProjectTasks(projectId);
  const members = useListProjectUsers(projectId);
  const [dialog, setDialog] = useState<DialogState>(null);
  const updateTask = useUpdateTask({ mutation: { onSettled: () => queryClient.invalidateQueries() } });

  const memberNames = new Map(members.data?.map(user => [user.id, user.displayName]));

  function changeStatus(task: TaskDto, status: ProjectTaskStatus) {
    const { title, description, assigneeId, deadline } = task;
    updateTask.mutate({ id: task.id, data: { title, description, status, assigneeId, deadline } });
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
                sx={{ p: 1.5, bgcolor: '#eaf0ed', borderTop: `3px solid ${color}` }}
              >
                <Stack direction="row" gap={1} alignItems="center" sx={{ mb: 1.5 }}>
                  <Typography variant="subtitle1" component="h4" fontWeight={650}>{label}</Typography>
                  <Chip label={cards.length} size="small" />
                </Stack>
                <Stack spacing={1.5}>
                  {cards.length === 0 && <Typography variant="body2" color="text.secondary">No tasks</Typography>}
                  {cards.map(task => (
                    <Card key={task.id} variant="outlined">
                      <CardActionArea onClick={() => setDialog({ mode: 'edit', task })}>
                        <CardContent sx={{ pb: 1 }}>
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
                      <Box sx={{ px: 2, pb: 1.5 }}>
                        <TextField
                          select
                          size="small"
                          fullWidth
                          label="Status"
                          value={task.status}
                          disabled={updateTask.isPending}
                          onChange={event => changeStatus(task, event.target.value as ProjectTaskStatus)}
                        >
                          {taskStatuses.map(option => (
                            <MenuItem key={option.value} value={option.value}>{option.label}</MenuItem>
                          ))}
                        </TextField>
                      </Box>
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
