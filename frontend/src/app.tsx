import { Route, Routes } from 'react-router-dom'
import HomePage from './pages/HomePage'
import RegisterPage from './pages/RegisterPage'
import LoginPage from './pages/LoginPage'
import ProfilePage from './pages/ProfilePage'
import ClassListPage from './pages/ClassListPage'
import NewClassPage from './pages/NewClassPage'
import ClassDetailsPage from './pages/ClassDetailsPage'
import JoinClassPage from './pages/JoinClassPage'
import ClassTasksPage from './pages/ClassTasksPage'
import CreateGbifTasksPage from './pages/CreateGbifTasksPage'
import CreateTeacherTaskPage from './pages/CreateTeacherTaskPage'
import NotFoundPage from './pages/NotFoundPage'
import StudentTaskPage from './pages/StudentTaskPage'
import StudentTasksPage from './pages/StudentTasksPage'
import ProtectedRoute from './components/protectedRoute'
import AboutPage from './pages/AboutPage'
import PrivacyPage from './pages/PrivacyPage'

export default function App() {
  return (
    <Routes>
      <Route path="/" element={<HomePage />} />
      <Route path="/register" element={<RegisterPage />} />
      <Route path="/login" element={<LoginPage />} />
      <Route path="/about" element={<AboutPage />} />
      <Route path="/privacy" element={<PrivacyPage />} />
      <Route element={<ProtectedRoute />}>
        <Route path="/profile" element={<ProfilePage />} />
      </Route>
      <Route element={<ProtectedRoute allowedRoles={['Teacher']} />}>
        <Route path="/classes" element={<ClassListPage />} />
        <Route path="/classes/new" element={<NewClassPage />} />
        <Route path="/classes/:id" element={<ClassDetailsPage />} />
        <Route path="/classes/:id/tasks" element={<ClassTasksPage />} />
        <Route path="/classes/:id/tasks/gbif" element={<CreateGbifTasksPage />} />
        <Route path="/classes/:id/tasks/new" element={<CreateTeacherTaskPage />} />
      </Route>
      <Route element={<ProtectedRoute allowedRoles={['Student']} />}>
        <Route path="/join" element={<JoinClassPage />} />
        <Route path="/tasks" element={<StudentTasksPage />} />
        <Route path="/tasks/:id" element={<StudentTaskPage />} />
      </Route>
      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  )
}
