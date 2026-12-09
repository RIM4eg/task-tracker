import { useState, type FormEvent } from 'react';
import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack, TextField } from '@mui/material';
import { useQueryClient } from '@tanstack/react-query';
import { useCreateProject, useUpdateProject } from '../api/generated/tracker';
import type { ProjectDto } from '../api/generated/models';
import { errorMessage } from '../api/errors';

interface ProjectDialogProps {
  /** Project to edit; omit to create a new one. */
  project?: ProjectDto;
  onClose: () => void;
  onSaved: (project: ProjectDto) => void;
}

export function ProjectDialog({ project, onClose, onSaved }: ProjectDialogProps) {
  const queryClient = useQueryClient();
  const [name, setName] = useState(project?.name ?? '');
  const [description, setDescription] = useState(project?.description ?? '');
  const mutation = { onSuccess: async (saved: ProjectDto) => { await queryClient.invalidateQueries(); onSaved(saved); } };
  const createProject = useCreateProject({ mutation });
  const updateProject = useUpdateProject({ mutation });
  const saving = createProject.isPending || updateProject.isPending;
  const error = createProject.error ?? updateProject.error;

  function submit(event: FormEvent) {
    event.preventDefault();
    const data = { name, description: description || null };
    if (project) {
      updateProject.mutate({ id: project.id, data });
    } else {
      createProject.mutate({ data });
    }
  }

  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="sm" aria-labelledby="project-dialog-title">
      <form onSubmit={submit}>
        <DialogTitle id="project-dialog-title">{project ? 'Edit project' : 'New project'}</DialogTitle>
        <DialogContent dividers>
          <Stack spacing={2}>
            {error && <Alert severity="error">{errorMessage(error)}</Alert>}
            <TextField
              label="Name"
              value={name}
              onChange={event => setName(event.target.value)}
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
              slotProps={{ htmlInput: { maxLength: 2000 } }}
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="contained" disabled={saving}>{project ? 'Save' : 'Create'}</Button>
        </DialogActions>
      </form>
    </Dialog>
  );
}
