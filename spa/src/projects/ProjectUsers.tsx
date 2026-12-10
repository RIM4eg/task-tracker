import { useState } from 'react';
import {
  Alert, Box, Button, CircularProgress, List, ListItem, ListItemText, MenuItem, Stack, TextField, Typography,
} from '@mui/material';
import { useQueryClient } from '@tanstack/react-query';
import {
  useAddProjectUser, useListProjectUsers, useListUsers, useRemoveProjectUser,
} from '../api/generated/tracker';
import { errorMessage } from '../api/errors';

/** Lists the users who work in a project and lets them be added or removed. */
export function ProjectUsers({ projectId }: { projectId: string }) {
  const queryClient = useQueryClient();
  const members = useListProjectUsers(projectId);
  const users = useListUsers();
  const [userToAdd, setUserToAdd] = useState('');
  const mutation = { onSuccess: async () => { setUserToAdd(''); await queryClient.invalidateQueries(); } };
  const addUser = useAddProjectUser({ mutation });
  const removeUser = useRemoveProjectUser({ mutation });
  const error = addUser.error ?? removeUser.error;

  const memberIds = new Set(members.data?.map(user => user.id));
  const candidates = users.data?.filter(user => !memberIds.has(user.id)) ?? [];

  return (
    <Box component="section" aria-labelledby="project-users-title">
      <Typography id="project-users-title" variant="h6" component="h3" gutterBottom>Users</Typography>
      {members.isPending && <CircularProgress size={24} aria-label="Loading project users" />}
      {members.isError && <Alert severity="error">Could not load project users. {errorMessage(members.error)}</Alert>}
      {error && <Alert severity="error" sx={{ mb: 2 }}>{errorMessage(error)}</Alert>}
      {members.data?.length === 0 && <Typography color="text.secondary">No users in this project yet.</Typography>}
      {members.data && members.data.length > 0 && (
        <List dense disablePadding>
          {members.data.map(user => (
            <ListItem
              key={user.id}
              disableGutters
              secondaryAction={(
                <Button
                  size="small"
                  color="error"
                  disabled={removeUser.isPending}
                  onClick={() => removeUser.mutate({ id: projectId, userId: user.id })}
                >
                  Remove
                </Button>
              )}
            >
              <ListItemText primary={user.displayName} secondary={user.email} />
            </ListItem>
          ))}
        </List>
      )}

      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} sx={{ mt: 2 }}>
        <TextField
          select
          size="small"
          label="Add user"
          value={userToAdd}
          onChange={event => setUserToAdd(event.target.value)}
          disabled={candidates.length === 0}
          helperText={users.isSuccess && candidates.length === 0 ? 'All users are already in this project.' : undefined}
          sx={{ minWidth: 260 }}
        >
          {candidates.map(user => (
            <MenuItem key={user.id} value={user.id}>{user.displayName} · {user.email}</MenuItem>
          ))}
        </TextField>
        <Button
          variant="outlined"
          disabled={!userToAdd || addUser.isPending}
          onClick={() => addUser.mutate({ id: projectId, userId: userToAdd })}
          sx={{ alignSelf: 'flex-start' }}
        >
          Add
        </Button>
      </Stack>
    </Box>
  );
}
