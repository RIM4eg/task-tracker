import { useState } from 'react';
import {
  Alert, Box, Button, CircularProgress, List, ListItemButton, ListItemText, Paper, Stack, Typography,
} from '@mui/material';
import { useQueryClient } from '@tanstack/react-query';
import { useDeleteProject, useListProjects } from '../api/generated/tracker';
import type { ProjectDto } from '../api/generated/models';
import { errorMessage } from '../api/errors';
import { ProjectDialog } from './ProjectDialog';
import { ProjectTasks } from './ProjectTasks';
import { ProjectUsers } from './ProjectUsers';

type DialogState = { mode: 'create' } | { mode: 'edit'; project: ProjectDto } | null;

export function ProjectsPage() {
  const queryClient = useQueryClient();
  const projects = useListProjects();
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [dialog, setDialog] = useState<DialogState>(null);
  const deleteProject = useDeleteProject({
    mutation: {
      onSuccess: async () => {
        setSelectedId(null);
        await queryClient.invalidateQueries();
      },
    },
  });

  const selected = projects.data?.find(project => project.id === selectedId) ?? projects.data?.[0];

  return (
    <Stack spacing={3}>
      <Stack direction="row" justifyContent="space-between" alignItems="center">
        <Typography variant="h4" component="h1" fontWeight={700}>Projects</Typography>
        <Button variant="contained" onClick={() => setDialog({ mode: 'create' })}>New project</Button>
      </Stack>

      {projects.isPending && <CircularProgress size={24} aria-label="Loading projects" />}
      {projects.isError && (
        <Alert severity="error" action={<Button onClick={() => void projects.refetch()}>Retry</Button>}>
          Could not load projects. {errorMessage(projects.error)}
        </Alert>
      )}
      {projects.isSuccess && projects.data.length === 0 && (
        <Alert severity="info">No projects yet. Create the first one.</Alert>
      )}

      {selected && (
        <Box sx={{ display: 'grid', gap: 3, gridTemplateColumns: { xs: '1fr', md: '280px minmax(0, 1fr)' } }}>
          <Paper variant="outlined">
            <List aria-label="Projects" disablePadding>
              {projects.data?.map(project => (
                <ListItemButton
                  key={project.id}
                  selected={project.id === selected.id}
                  onClick={() => setSelectedId(project.id)}
                >
                  <ListItemText primary={project.name} slotProps={{ primary: { noWrap: true } }} />
                </ListItemButton>
              ))}
            </List>
          </Paper>

          <Paper variant="outlined" sx={{ p: { xs: 2, md: 3 } }}>
            <Stack spacing={3}>
              <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" gap={2}>
                <Box sx={{ minWidth: 0 }}>
                  <Typography variant="h5" component="h2" fontWeight={650} sx={{ overflowWrap: 'anywhere' }}>
                    {selected.name}
                  </Typography>
                  <Typography color="text.secondary" sx={{ whiteSpace: 'pre-wrap', mt: 1 }}>
                    {selected.description || 'No description.'}
                  </Typography>
                </Box>
                <Stack direction="row" spacing={1} sx={{ flexShrink: 0, alignSelf: 'flex-start' }}>
                  <Button variant="outlined" onClick={() => setDialog({ mode: 'edit', project: selected })}>Edit</Button>
                  <Button
                    color="error"
                    disabled={deleteProject.isPending}
                    onClick={() => {
                      if (window.confirm(`Delete project "${selected.name}"?`)) {
                        deleteProject.mutate({ id: selected.id });
                      }
                    }}
                  >
                    Delete
                  </Button>
                </Stack>
              </Stack>
              {deleteProject.isError && <Alert severity="error">{errorMessage(deleteProject.error)}</Alert>}
              <ProjectTasks key={selected.id} projectId={selected.id} />
              <ProjectUsers projectId={selected.id} />
            </Stack>
          </Paper>
        </Box>
      )}

      {dialog && (
        <ProjectDialog
          project={dialog.mode === 'edit' ? dialog.project : undefined}
          onClose={() => setDialog(null)}
          onSaved={project => {
            setSelectedId(project.id);
            setDialog(null);
          }}
        />
      )}
    </Stack>
  );
}
