import { useState } from 'react';
import { AppBar, Box, Container, Tab, Tabs, Toolbar, Typography } from '@mui/material';
import { ProjectsPage } from './projects/ProjectsPage';
import { UsersPage } from './users/UsersPage';

type Page = 'projects' | 'users';

export function App() {
  const [page, setPage] = useState<Page>('projects');

  return (
    <>
      <AppBar position="static" elevation={0} sx={{ bgcolor: '#143c37' }}>
        <Toolbar sx={{ flexWrap: 'wrap', columnGap: 3 }}>
          <Typography variant="h6" component="div" noWrap>Engineering Task Tracker</Typography>
          <Box sx={{ flexGrow: 1 }} />
          <Tabs
            value={page}
            onChange={(_, value: Page) => setPage(value)}
            textColor="inherit"
            TabIndicatorProps={{ sx: { bgcolor: '#fff' } }}
            aria-label="Sections"
          >
            <Tab value="projects" label="Projects" />
            <Tab value="users" label="Users" />
          </Tabs>
        </Toolbar>
      </AppBar>
      <Container component="main" maxWidth="lg" sx={{ py: { xs: 3, md: 5 } }}>
        {page === 'projects' ? <ProjectsPage /> : <UsersPage />}
      </Container>
    </>
  );
}
