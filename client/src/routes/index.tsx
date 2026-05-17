import { Navigate, useRoutes } from 'react-router-dom'
import { MainLayout } from '../layouts/MainLayout'
import { ProjectsProvider } from '../contexts/ProjectsContext'
import { ProtectedRoute } from './ProtectedRoute'
import { HomePage } from '../pages/HomePage'
import { LoginPage } from '../pages/LoginPage'
import { ProjectPage } from '../pages/ProjectPage'
import { ProjectNewPage } from '../pages/ProjectNewPage'
import { ProfilePage } from '../pages/ProfilePage'
import { AdminUsersPage } from '../pages/AdminUsersPage'

function ProtectedLayout() {
  return (
    <ProtectedRoute>
      <ProjectsProvider>
        <MainLayout />
      </ProjectsProvider>
    </ProtectedRoute>
  )
}

const routes = [
  { path: '/login', element: <LoginPage /> },
  {
    path: '/',
    element: <ProtectedLayout />,
    children: [
      { index: true, element: <HomePage /> },
      { path: 'projects/new', element: <ProjectNewPage /> },
      { path: 'projects/:projectId', element: <ProjectPage /> },
      { path: 'profile', element: <ProfilePage /> },
      { path: 'admin/users', element: <AdminUsersPage /> },
    ],
  },
  { path: '*', element: <Navigate to="/" replace /> },
]

export function AppRoutes() {
  return useRoutes(routes)
}
