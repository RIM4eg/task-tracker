import { useState, type FormEvent } from 'react';
import {
  Alert, Box, Button, Chip, CircularProgress, List, ListItemButton, ListItemText, Paper, Stack, TextField, Typography,
} from '@mui/material';
import { useQueryClient } from '@tanstack/react-query';
import { useCreateUser, useListUserProjects, useListUsers } from '../api/generated/tracker';
import { errorMessage } from '../api/errors';

function CreateUserForm({ onCreated }: { onCreated: (userId: string) => void }) {
  const queryClient = useQueryClient();
  const [displayName, setDisplayName] = useState('');
  const [email, setEmail] = useState('');
  const createUser = useCreateUser({
    mutation: {
      onSuccess: async user => {
        setDisplayName('');
        setEmail('');
        await queryClient.invalidateQueries();
        onCreated(user.id);
      },
    },
  });

  function submit(event: FormEvent) {
    event.preventDefault();
    createUser.mutate({ data: { displayName, email } });
  }

  return (
    <Paper variant="outlined" component="form" onSubmit={submit} sx={{ p: 2 }} aria-label="New user">
      <Stack spacing={2}>
        <Typography variant="h6" component="h2">New user</Typography>
        {createUser.isError && <Alert severity="error">{errorMessage(createUser.error)}</Alert>}
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
          <TextField
            label="Display name"
            size="small"
            value={displayName}
            onChange={event => setDisplayName(event.target.value)}
            required
            slotProps={{ htmlInput: { maxLength: 120 } }}
            sx={{ flex: 1 }}
          />
          <TextField
            label="Email"
            type="email"
            size="small"
            value={email}
            onChange={event => setEmail(event.target.value)}
            required
            slotProps={{ htmlInput: { maxLength: 320 } }}
            sx={{ flex: 1 }}
          />
          <Button type="submit" variant="contained" disabled={createUser.isPending}>Create</Button>
        </Stack>
      </Stack>
    </Paper>
  );
}

function UserProjects({ userId }: { userId: string }) {
  const projects = useListUserProjects(userId);

  if (projects.isPending) {
    return <CircularProgress size={20} aria-label="Loading user projects" />;
  }
  if (projects.isError) {
    return <Alert severity="error">Could not load projects. {errorMessage(projects.error)}</Alert>;
  }
  if (projects.data.length === 0) {
    return <Typography color="text.secondary">Not in any project yet.</Typography>;
  }

  return (
    <Stack direction="row" flexWrap="wrap" gap={1}>
      {projects.data.map(project => <Chip key={project.id} label={project.name} />)}
    </Stack>
  );
}

export function UsersPage() {
  const users = useListUsers();
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const selected = users.data?.find(user => user.id === selectedId) ?? users.data?.[0];

  return (
    <Stack spacing={3}>
      <Typography variant="h4" component="h1" fontWeight={700}>Users</Typography>
      <CreateUserForm onCreated={setSelectedId} />

      {users.isPending && <CircularProgress size={24} aria-label="Loading users" />}
      {users.isError && (
        <Alert severity="error" action={<Button onClick={() => void users.refetch()}>Retry</Button>}>
          Could not load users. {errorMessage(users.error)}
        </Alert>
      )}
      {users.isSuccess && users.data.length === 0 && <Alert severity="info">No users yet.</Alert>}

      {selected && (
        <Box sx={{ display: 'grid', gap: 3, gridTemplateColumns: { xs: '1fr', md: '280px minmax(0, 1fr)' } }}>
          <Paper variant="outlined">
            <List aria-label="Users" disablePadding>
              {users.data?.map(user => (
                <ListItemButton key={user.id} selected={user.id === selected.id} onClick={() => setSelectedId(user.id)}>
                  <ListItemText
                    primary={user.displayName}
                    secondary={user.email}
                    slotProps={{ primary: { noWrap: true }, secondary: { noWrap: true } }}
                  />
                </ListItemButton>
              ))}
            </List>
          </Paper>
          <Paper variant="outlined" sx={{ p: { xs: 2, md: 3 } }}>
            <Stack spacing={2}>
              <Box>
                <Typography variant="h5" component="h2" fontWeight={650}>{selected.displayName}</Typography>
                <Typography color="text.secondary">{selected.email}</Typography>
              </Box>
              <Typography variant="h6" component="h3">Projects</Typography>
              <UserProjects userId={selected.id} />
            </Stack>
          </Paper>
        </Box>
      )}
    </Stack>
  );
}
