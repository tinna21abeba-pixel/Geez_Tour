import { Link, Navigate, useLocation } from 'react-router-dom';
import { useAuth } from './AuthContext';

export default function ProtectedRoute({ allowedRoles, children }) {
  const { isAuthenticated, isLoading, hasRole } = useAuth();
  const location = useLocation();

  if (isLoading) {
    return (
      <div className="mx-auto max-w-6xl px-4 py-10">
        <p className="text-sm text-stone-600">Checking session...</p>
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  if (allowedRoles && allowedRoles.length > 0 && !hasRole(...allowedRoles)) {
    return (
      <div className="mx-auto max-w-2xl px-4 py-12">
        <div className="rounded-xl border border-red-200 bg-white p-8">
          <h1 className="text-xl font-bold text-red-700">Access Denied</h1>
          <p className="mt-2 text-sm text-stone-600">
            Your account does not have permission to view this page. Required role:{' '}
            <span className="font-semibold text-stone-900">{allowedRoles.join(' or ')}</span>.
          </p>
          <Link
            to="/"
            className="mt-6 inline-block rounded-lg bg-brand-green px-4 py-2 text-sm font-medium text-white hover:opacity-90"
          >
            Back to Home
          </Link>
        </div>
      </div>
    );
  }

  return children;
}
