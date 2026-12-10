import { useState, type FormEvent } from 'react';
import {
  Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Divider, MenuItem, Stack, TextField,
} from '@mui/material';
import { useQueryClient } from '@tanstack/react-query';
import { useCreateTask, useDeleteTask, useUpdateTask } from '../api/generated/tracker';
import { ProjectTaskStatus, type TaskDto, type UserDto } from '../api/generated/models';
import { errorMessage } from '../api/errors';
import { TaskAttachments } from './TaskAttachments';
import { TaskComments } from './TaskComments';
import { taskStatuses } from './taskStatus';

interface TaskDialogProps {
  projectId: string;
  /** Users who work in the project; only they can be assigned. */
  members: UserDto[];
  /** Task to edit; omit to create a new one. */
  task?: TaskDto;
  onClose: () => void;
}

export function TaskDialog({ projectId, members, task, onClose }: TaskDialogProps) {
  const queryClient = useQueryClient();
  const [title, setTitle] = useState(task?.title ?? '');
  const [description, setDescription] = useState(task?.description ?? '');
  const [status, setStatus] = useState<ProjectTaskStatus>(task?.status ?? ProjectTaskStatus.Todo);
  const [assigneeId, setAssigneeId] = useState(task?.assigneeId ?? '');
  const [deadline, setDeadline] = useState(task?.deadline ?? '');
  const mutation = { onSuccess: async () => { await queryClient.invalidateQueries(); onClose(); } };
  const createTask = useCreateTask({ mutation });
  const updateTask = useUpdateTask({ mutation });
  const deleteTask = useDeleteTask({ mutation });
  const saving = createTask.isPending || updateTask.isPending || deleteTask.isPending;
  const error = createTask.error ?? updateTask.error ?? deleteTask.error;

  function submit(event: FormEvent) {
    event.preventDefault();
    const data = {
      title,
      description: description || null,
      status,
      assigneeId: assigneeId || null,
      deadline: deadline || null,
    };
    if (task) {
      updateTask.mutate({ id: task.id, data });
    } else {
      createTask.mutate({ projectId, data });
    }
  }

  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="sm" aria-labelledby="task-dialog-title">
      <form onSubmit={submit}>
        <DialogTitle id="task-dialog-title">{task ? 'Edit task' : 'New task'}</DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2}>
            {error && <Alert severity="error">{errorMessage(error)}</Alert>}
            <TextField
              label="Title"
              value={title}
              onChange={event => setTitle(event.target.value)}
              required
              autoFocus
              slotProps={{ htmlInput: { maxLength: 200 } }}
            />
            <TextField
              label="Description"
              value={description}
              onChange={event => setDescription(event.target.value)}
              multiline
              minRows={3}
              slotProps={{ htmlInput: { maxLength: 4000 } }}
            />
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
              <TextField
                select
                label="Status"
                value={status}
                onChange={event => setStatus(event.target.value as ProjectTaskStatus)}
                fullWidth
              >
                {taskStatuses.map(option => <MenuItem key={option.value} value={option.value}>{option.label}</MenuItem>)}
              </TextField>
              <TextField
                type="date"
                label="Deadline"
                value={deadline}
                onChange={event => setDeadline(event.target.value)}
                fullWidth
                slotProps={{ inputLabel: { shrink: true } }}
              />
            </Stack>
            <TextField
              select
              label="Assignee"
              value={assigneeId}
              onChange={event => setAssigneeId(event.target.value)}
              helperText={members.length === 0 ? 'Add users to the project to assign tasks.' : undefined}
            >
              <MenuItem value="">Unassigned</MenuItem>
              {members.map(user => <MenuItem key={user.id} value={user.id}>{user.displayName}</MenuItem>)}
            </TextField>
            {task && (
              <>
                <Divider />
                <TaskAttachments taskId={task.id} />
                <Divider />
                <TaskComments taskId={task.id} members={members} />
              </>
            )}
          </Stack>
        </DialogContent>
        <DialogActions>
          {task && (
            <Button
              color="error"
              disabled={saving}
              onClick={() => {
                if (window.confirm(`Delete task "${task.title}"?`)) {
                  deleteTask.mutate({ id: task.id });
                }
              }}
            >
              Delete
            </Button>
          )}
          <Box sx={{ flexGrow: 1 }} />
          <Button onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="contained" disabled={saving}>{task ? 'Save' : 'Create'}</Button>
        </DialogActions>
      </form>
    </Dialog>
  );
}
