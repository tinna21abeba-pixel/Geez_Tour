import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { apiClient } from '../../services/apiClient';
import { useAuth } from '../auth/AuthContext';

const ROLES = ['Visitor', 'ContentManager', 'Admin'];

export default function AdminPage() {
  const { user: currentUser } = useAuth();
  const queryClient = useQueryClient();

  const { data: users, isLoading, isError, error } = useQuery({
    queryKey: ['admin-users'],
    queryFn: () => apiClient.get('/admin/users')
  });

  const updateRoleMutation = useMutation({
    mutationFn: ({ id, role }) => apiClient.patch(`/admin/users/${id}/role`, { role }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-users'] });
    }
  });

  return (
    <div className="mx-auto max-w-5xl px-4 py-10">
      <div className="rounded-xl border border-stone-200 bg-white p-8">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div>
            <h1 className="text-2xl font-bold text-brand-green">Admin Dashboard</h1>
            <p className="mt-1 text-sm text-stone-600">
              Role-restricted page for Admin users only. Manage user roles below.
            </p>
          </div>
          <Link
            to="/manage"
            className="rounded-lg bg-brand-green px-4 py-2 text-sm font-semibold text-white hover:opacity-90"
          >
            Manage Destinations
          </Link>
        </div>

        {isLoading && <p className="mt-6 text-sm text-stone-600">Loading users...</p>}
        {isError && <p className="mt-6 text-sm text-red-700">{error.message}</p>}
        {updateRoleMutation.isError && (
          <p className="mt-4 text-sm text-red-700">{updateRoleMutation.error.message}</p>
        )}

        {users && (
          <div className="mt-6 overflow-x-auto">
            <table className="w-full border-collapse text-left text-sm">
              <thead>
                <tr className="border-b border-stone-200 text-stone-500">
                  <th className="py-3 pr-4 font-medium">Name</th>
                  <th className="py-3 pr-4 font-medium">Email</th>
                  <th className="py-3 pr-4 font-medium">Current Role</th>
                  <th className="py-3 font-medium">Assign Role</th>
                </tr>
              </thead>
              <tbody>
                {users.map((item) => {
                  const activeRole = item.roles?.[0] || 'Visitor';
                  const isSelf = item.id === currentUser?.id;

                  return (
                    <tr key={item.id} className="border-b border-stone-100">
                      <td className="py-3 pr-4 font-medium text-stone-900">{item.fullName}</td>
                      <td className="py-3 pr-4 text-stone-700">{item.email}</td>
                      <td className="py-3 pr-4 font-medium text-brand-green">{activeRole}</td>
                      <td className="py-3">
                        <select
                          value={activeRole}
                          disabled={isSelf || updateRoleMutation.isPending}
                          onChange={(e) => updateRoleMutation.mutate({ id: item.id, role: e.target.value })}
                          className="rounded-lg border border-stone-300 bg-white px-3 py-1.5 text-sm disabled:opacity-50"
                        >
                          {ROLES.map((role) => (
                            <option key={role} value={role}>
                              {role}
                            </option>
                          ))}
                        </select>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
