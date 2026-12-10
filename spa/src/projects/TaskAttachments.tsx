import { useRef } from 'react';
import { Alert, Box, Button, CircularProgress, Link, List, ListItem, ListItemText, Typography } from '@mui/material';
import { useQueryClient } from '@tanstack/react-query';
import {
  useDeleteAttachment, useListTaskAttachments, useUploadTaskAttachment,
} from '../api/generated/tracker';
import { errorMessage } from '../api/errors';

function formatSize(bytes: number) {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / 1024 / 1024).toFixed(1)} MB`;
}

/** Lists files attached to a task and lets them be uploaded, downloaded, or deleted. */
export function TaskAttachments({ taskId }: { taskId: string }) {
  const queryClient = useQueryClient();
  const input = useRef<HTMLInputElement>(null);
  const attachments = useListTaskAttachments(taskId);
  const mutation = { onSuccess: () => queryClient.invalidateQueries() };
  const upload = useUploadTaskAttachment({ mutation });
  const remove = useDeleteAttachment({ mutation });
  const error = upload.error ?? remove.error;

  function uploadFile(file: File | undefined) {
    if (file) {
      upload.mutate({ taskId, data: { file } });
    }
  }

  return (
    <Box component="section" aria-labelledby="task-attachments-title">
      <Typography id="task-attachments-title" variant="subtitle1" component="h3" fontWeight={650} gutterBottom>
        Attachments
      </Typography>
      {attachments.isPending && <CircularProgress size={24} aria-label="Loading attachments" />}
      {attachments.isError && (
        <Alert severity="error">Could not load attachments. {errorMessage(attachments.error)}</Alert>
      )}
      {error && <Alert severity="error" sx={{ mb: 1 }}>{errorMessage(error)}</Alert>}
      {attachments.data?.length === 0 && <Typography color="text.secondary">No attachments.</Typography>}
      {attachments.data && attachments.data.length > 0 && (
        <List dense disablePadding>
          {attachments.data.map(attachment => (
            <ListItem
              key={attachment.id}
              disableGutters
              secondaryAction={(
                <Button
                  size="small"
                  color="error"
                  disabled={remove.isPending}
                  onClick={() => remove.mutate({ id: attachment.id })}
                >
                  Delete
                </Button>
              )}
            >
              <ListItemText
                primary={<Link href={`/api/attachments/${attachment.id}/content`} download>{attachment.fileName}</Link>}
                secondary={formatSize(attachment.sizeBytes)}
                slotProps={{ primary: { sx: { overflowWrap: 'anywhere', pr: 8 } } }}
              />
            </ListItem>
          ))}
        </List>
      )}

      <input
        ref={input}
        type="file"
        hidden
        onChange={event => {
          uploadFile(event.target.files?.[0]);
          event.target.value = '';
        }}
      />
      <Button
        variant="outlined"
        size="small"
        disabled={upload.isPending}
        onClick={() => input.current?.click()}
        sx={{ mt: 1 }}
      >
        {upload.isPending ? 'Uploading…' : 'Attach file'}
      </Button>
      <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 0.5 }}>
        Up to 25 MB.
      </Typography>
    </Box>
  );
}
