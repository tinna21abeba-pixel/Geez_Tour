import { useQuery } from '@tanstack/react-query';
import { apiClient } from '../../services/apiClient';
import { useAuth } from './AuthContext';

export default function ProfilePage() {
  const { user } = useAuth();
  const { data, isLoading, isError, error } = useQuery({
    queryKey: ['me'],
    queryFn: () => apiClient.get('/users/me')
  });

  const profile = data || user;

  return (
    <div className="mx-auto max-w-3xl px-4 py-10">
      <div className="rounded-xl border border-stone-200 bg-white p-8">
        <h1 className="text-2xl font-bold text-brand-green">My Profile</h1>
        <p className="mt-1 text-sm text-stone-600">
          Protected page available to any authenticated user.
        </p>

        {isLoading && <p className="mt-6 text-sm text-stone-600">Loading profile...</p>}
        {isError && <p className="mt-6 text-sm text-red-700">{error.message}</p>}

        {profile && (
          <dl className="mt-6 grid gap-4 border-t border-stone-100 pt-6 sm:grid-cols-2">
            <div>
              <dt className="text-xs font-medium uppercase text-stone-500">Full Name</dt>
              <dd className="mt-1 text-sm font-semibold text-stone-900">{profile.fullName}</dd>
            </div>
            <div>
              <dt className="text-xs font-medium uppercase text-stone-500">Email</dt>
              <dd className="mt-1 text-sm font-semibold text-stone-900">{profile.email}</dd>
            </div>
            <div>
              <dt className="text-xs font-medium uppercase text-stone-500">Language</dt>
              <dd className="mt-1 text-sm font-semibold text-stone-900">{profile.preferredLanguage}</dd>
            </div>
            <div>
              <dt className="text-xs font-medium uppercase text-stone-500">Roles</dt>
              <dd className="mt-1 text-sm font-semibold text-brand-green">
                {(profile.roles || []).join(', ')}
              </dd>
            </div>
          </dl>
        )}
      </div>
    </div>
  );
}
