import { useState } from 'react';
import {
  Alert, AppBar, Box, Button, Card, CardActionArea, CardContent, Chip, CircularProgress,
  Container, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Paper, Stack,
  TextField, Toolbar, Typography,
} from '@mui/material';
import { useGetTask, useListProjects, useListTasks } from './api/generated/tracker';
import type { TaskStatus, TaskSummary } from './api/generated/models';

const columns: { status: TaskStatus; label: string; color: string }[] = [
  { status: 'todo', label: 'To do', color: '#6b827e' },
  { status: 'in_progress', label: 'In progress', color: '#b46522' },
  { status: 'done', label: 'Done', color: '#287357' },
];

function dateLabel(value: string) {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(value));
}

function TaskMetadata({ task }: { task: TaskSummary }) {
  return (
    <Stack spacing={0.5}>
      <Typography variant="body2" color="text.secondary">Assignee · {task.assignee ?? 'Unassigned'}</Typography>
      <Typography variant="body2" color="text.secondary">Deadline · {task.deadline ? dateLabel(task.deadline) : 'No deadline'}</Typography>
    </Stack>
  );
}

function TaskDialog({ taskId, close }: { taskId: string; close: () => void }) {
  const task = useGetTask(taskId);
  return (
    <Dialog open onClose={close} fullWidth maxWidth="sm" aria-labelledby="task-title">
      <DialogTitle id="task-title">{task.data?.title ?? 'Task details'}</DialogTitle>
      <DialogContent dividers>
        {task.isPending && <CircularProgress size={24} aria-label="Loading task" />}
        {task.isError && <Alert severity="error" action={<Button onClick={() => void task.refetch()}>Retry</Button>}>Could not load this task.</Alert>}
        {task.data && (
          <Stack spacing={3}>
            <TaskMetadata task={task.data} />
            <Typography sx={{ whiteSpace: 'pre-wrap' }}>{task.data.description}</Typography>
            <Box>
              <Typography variant="h6" component="h3" gutterBottom>Comments</Typography>
              {task.data.comments.length === 0 && <Typography color="text.secondary">No comments yet.</Typography>}
              <Stack spacing={2}>
                {task.data.comments.map(comment => (
                  <Box key={comment.id}>
                    <Typography variant="subtitle2">{comment.author} · {dateLabel(comment.createdAt)}</Typography>
                    <Typography variant="body2" sx={{ whiteSpace: 'pre-wrap' }}>{comment.body}</Typography>
                  </Box>
                ))}
              </Stack>
            </Box>
            <Box>
              <Typography variant="h6" component="h3" gutterBottom>Attachments</Typography>
              {task.data.attachments.length === 0 && <Typography color="text.secondary">No attachments.</Typography>}
              <Stack alignItems="flex-start">
                {task.data.attachments.map(file => file.downloadUrl
                  ? <Button key={file.id} href={file.downloadUrl} download>{file.fileName}</Button>
                  : <Typography key={file.id}>{file.fileName}</Typography>)}
              </Stack>
            </Box>
          </Stack>
        )}
      </DialogContent>
      <DialogActions><Button onClick={close}>Close</Button></DialogActions>
    </Dialog>
  );
}

export function App() {
  const [selectedProject, selectProject] = useState('');
  const [selectedTask, selectTask] = useState<string | null>(null);
  const projects = useListProjects();
  const project = projects.data?.find(item => item.id === selectedProject) ?? projects.data?.[0];
  const tasks = useListTasks(project?.id ?? '', { query: { enabled: Boolean(project) } });

  return (
    <>
      <AppBar position="static" elevation={0} sx={{ bgcolor: '#143c37' }}>
        <Toolbar>
          <Typography variant="h6" component="div" sx={{ flexGrow: 1 }}>Engineering Task Tracker</Typography>
        </Toolbar>
      </AppBar>
      <Container component="main" maxWidth="lg" sx={{ py: { xs: 3, md: 5 } }}>
        <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" spacing={2} sx={{ mb: 3 }}>
          <Typography variant="h4" component="h1" fontWeight={700}>Task board</Typography>
          {project && (
            <TextField select label="Project" size="small" value={project.id} onChange={event => {
              selectProject(event.target.value);
              selectTask(null);
            }} sx={{ minWidth: 250 }}>
              {projects.data?.map(item => <MenuItem key={item.id} value={item.id}>{item.name}</MenuItem>)}
            </TextField>
          )}
        </Stack>
        {(projects.isPending || (project && tasks.isPending)) && <CircularProgress size={24} aria-label="Loading board" />}
        {projects.isError && <Alert severity="error" action={<Button onClick={() => void projects.refetch()}>Retry</Button>}>Could not load projects.</Alert>}
        {projects.isSuccess && !project && <Alert severity="info">No projects available.</Alert>}
        {project && tasks.isError && <Alert severity="error" action={<Button onClick={() => void tasks.refetch()}>Retry</Button>}>Could not load tasks.</Alert>}
        {project && tasks.data && (
          <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', md: 'repeat(3, minmax(0, 1fr))' } }}>
            {columns.map(({ status, label, color }) => {
              const cards = tasks.data.filter(task => task.status === status);
              return (
                <Paper component="section" aria-label={label} key={status} variant="outlined" sx={{ p: 2, minHeight: 230, bgcolor: '#eaf0ed', borderTop: `3px solid ${color}` }}>
                  <Stack direction="row" gap={1} alignItems="center" sx={{ mb: 2 }}>
                    <Typography variant="h6" component="h2">{label}</Typography>
                    <Chip label={cards.length} size="small" />
                  </Stack>
                  <Stack spacing={1.5}>
                    {cards.length === 0 && <Typography variant="body2" color="text.secondary">No tasks</Typography>}
                    {cards.map(task => (
                      <Card key={task.id} variant="outlined">
                        <CardActionArea onClick={() => selectTask(task.id)}>
                          <CardContent>
                            <Typography variant="subtitle1" component="h3" fontWeight={650} gutterBottom>{task.title}</Typography>
                            <TaskMetadata task={task} />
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
      </Container>
      {selectedTask && <TaskDialog taskId={selectedTask} close={() => selectTask(null)} />}
    </>
  );
}
