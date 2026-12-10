import { useState } from 'react';
import { Alert, Box, Button, CircularProgress, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useQueryClient } from '@tanstack/react-query';
import {
  useAddTaskComment, useDeleteComment, useListTaskComments, useListUsers,
} from '../api/generated/tracker';
import type { UserDto } from '../api/generated/models';
import { errorMessage } from '../api/errors';

interface TaskCommentsProps {
  taskId: string;
  /** Users who work in the project; they can write comments. */
  members: UserDto[];
}

/** Lists a task's comments, oldest first, and lets project users add or delete them. */
export function TaskComments({ taskId, members }: TaskCommentsProps) {
  const queryClient = useQueryClient();
  const comments = useListTaskComments(taskId);
  const users = useListUsers();
  const [authorId, setAuthorId] = useState('');
  const [body, setBody] = useState('');
  const addComment = useAddTaskComment({
    mutation: { onSuccess: async () => { setBody(''); await queryClient.invalidateQueries(); } },
  });
  const deleteComment = useDeleteComment({ mutation: { onSuccess: () => queryClient.invalidateQueries() } });
  const error = addComment.error ?? deleteComment.error;

  // Authors may have left the project since, so names come from all users.
  const userNames = new Map(users.data?.map(user => [user.id, user.displayName]));

  return (
    <Box component="section" aria-labelledby="task-comments-title">
      <Typography id="task-comments-title" variant="subtitle1" component="h3" fontWeight={650} gutterBottom>
        Comments
      </Typography>
      {comments.isPending && <CircularProgress size={24} aria-label="Loading comments" />}
      {comments.isError && <Alert severity="error">Could not load comments. {errorMessage(comments.error)}</Alert>}
      {error && <Alert severity="error" sx={{ mb: 2 }}>{errorMessage(error)}</Alert>}
      {comments.data?.length === 0 && <Typography color="text.secondary">No comments yet.</Typography>}
      <Stack spacing={1.5}>
        {comments.data?.map(comment => (
          <Box key={comment.id}>
            <Stack direction="row" justifyContent="space-between" alignItems="center">
              <Typography variant="subtitle2">{userNames.get(comment.authorId) ?? 'Unknown user'}</Typography>
              <Button
                size="small"
                color="error"
                disabled={deleteComment.isPending}
                onClick={() => deleteComment.mutate({ id: comment.id })}
              >
                Delete
              </Button>
            </Stack>
            <Typography variant="body2" sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{comment.body}</Typography>
          </Box>
        ))}
      </Stack>

      <Stack spacing={1} sx={{ mt: 2 }}>
        <TextField
          label="New comment"
          value={body}
          onChange={event => setBody(event.target.value)}
          multiline
          minRows={2}
          slotProps={{ htmlInput: { maxLength: 4000 } }}
        />
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
          <TextField
            select
            size="small"
            label="Author"
            value={authorId}
            onChange={event => setAuthorId(event.target.value)}
            disabled={members.length === 0}
            helperText={members.length === 0 ? 'Add users to the project to comment.' : undefined}
            sx={{ minWidth: 220 }}
          >
            {members.map(user => <MenuItem key={user.id} value={user.id}>{user.displayName}</MenuItem>)}
          </TextField>
          <Button
            variant="outlined"
            disabled={!authorId || !body.trim() || addComment.isPending}
            onClick={() => addComment.mutate({ taskId, data: { authorId, body } })}
            sx={{ alignSelf: 'flex-start' }}
          >
            Add comment
          </Button>
        </Stack>
      </Stack>
    </Box>
  );
}
