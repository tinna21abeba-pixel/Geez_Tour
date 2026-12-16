import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { apiClient } from '../../services/apiClient';
import { destinationsApi } from '../destinations/destinationsApi';

const STATUS_TABS = [
  { value: '', label: 'All' },
  { value: 'Published', label: 'Published' },
  { value: 'Draft', label: 'Draft' },
  { value: 'Archived', label: 'Archived' }
];

export default function ManageContentPage() {
  const queryClient = useQueryClient();
  const [statusFilter, setStatusFilter] = useState('');
  const [search, setSearch] = useState('');

  const { data: overview } = useQuery({
    queryKey: ['admin-overview'],
    queryFn: () => apiClient.get('/admin/overview')
  });

  const { data: destinationsPage, isLoading } = useQuery({
    queryKey: ['admin-destinations', { statusFilter, search }],
    queryFn: () =>
      destinationsApi.getAdminDestinations({
        status: statusFilter,
        search,
        page: 1,
        pageSize: 50
      })
  });

  const statusMutation = useMutation({
    mutationFn: ({ id, status }) => destinationsApi.updateStatus(id, status),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['admin-overview'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });
    }
  });

  const deleteMutation = useMutation({
    mutationFn: (id) => destinationsApi.remove(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['admin-overview'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });
    }
  });

  const destinations = destinationsPage?.items || [];

  return (
    <div className="mx-auto max-w-6xl space-y-8 px-4 py-10">
      <div className="rounded-xl border border-stone-200 bg-white p-8">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div>
            <h1 className="text-2xl font-bold text-brand-green">Content Dashboard</h1>
            <p className="mt-1 text-sm text-stone-600">
              Create, edit, upload photos, and publish or unpublish destinations.
            </p>
          </div>
          <Link
            to="/manage/destinations/new"
            className="rounded-lg bg-brand-green px-4 py-2.5 text-sm font-semibold text-white hover:opacity-90"
          >
            New Destination
          </Link>
        </div>

        {overview && (
          <div className="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
            <div className="rounded-lg bg-stone-50 p-4">
              <p className="text-xs uppercase text-stone-500">Published</p>
              <p className="mt-1 text-2xl font-bold text-emerald-700">{overview.publishedDestinations}</p>
            </div>
            <div className="rounded-lg bg-stone-50 p-4">
              <p className="text-xs uppercase text-stone-500">Drafts</p>
              <p className="mt-1 text-2xl font-bold text-amber-700">{overview.draftDestinations}</p>
            </div>
            <div className="rounded-lg bg-stone-50 p-4">
              <p className="text-xs uppercase text-stone-500">Archived</p>
              <p className="mt-1 text-2xl font-bold text-stone-700">{overview.archivedDestinations}</p>
            </div>
            <div className="rounded-lg bg-stone-50 p-4">
              <p className="text-xs uppercase text-stone-500">Media Photos</p>
              <p className="mt-1 text-2xl font-bold text-stone-900">{overview.totalMedia}</p>
            </div>
            <div className="rounded-lg bg-stone-50 p-4">
              <p className="text-xs uppercase text-stone-500">Users</p>
              <p className="mt-1 text-2xl font-bold text-stone-900">{overview.totalUsers}</p>
            </div>
          </div>
        )}
      </div>

      <div className="rounded-xl border border-stone-200 bg-white p-8">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div className="flex flex-wrap gap-2">
            {STATUS_TABS.map((tab) => (
              <button
                key={tab.label}
                type="button"
                onClick={() => setStatusFilter(tab.value)}
                className={`rounded-lg px-3 py-1.5 text-sm font-medium ${
                  statusFilter === tab.value
                    ? 'bg-brand-green text-white'
                    : 'border border-stone-300 text-stone-700 hover:bg-stone-50'
                }`}
              >
                {tab.label}
              </button>
            ))}
          </div>

          <input
            type="search"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Search destinations..."
            aria-label="Search managed destinations"
            className="w-full rounded-lg border border-stone-300 px-3 py-2 text-sm sm:w-64"
          />
        </div>

        {isLoading ? (
          <p className="mt-6 text-sm text-stone-600">Loading destinations...</p>
        ) : destinations.length === 0 ? (
          <p className="mt-6 text-sm text-stone-600">No destinations found.</p>
        ) : (
          <div className="mt-6 overflow-x-auto">
            <table className="w-full border-collapse text-left text-sm">
              <thead>
                <tr className="border-b border-stone-200 text-stone-500">
                  <th className="py-3 pr-4 font-medium">Destination</th>
                  <th className="py-3 pr-4 font-medium">Category</th>
                  <th className="py-3 pr-4 font-medium">Region</th>
                  <th className="py-3 pr-4 font-medium">Photos</th>
                  <th className="py-3 pr-4 font-medium">Status</th>
                  <th className="py-3 font-medium">Actions</th>
                </tr>
              </thead>
              <tbody>
                {destinations.map((item) => (
                  <tr key={item.id} className="border-b border-stone-100">
                    <td className="py-3 pr-4 font-medium text-stone-900">
                      {item.name}
                    </td>
                    <td className="py-3 pr-4 text-stone-700">{item.category}</td>
                    <td className="py-3 pr-4 text-stone-700">{item.region}</td>
                    <td className="py-3 pr-4 text-stone-700">{item.images?.length || 0}</td>
                    <td className="py-3 pr-4">
                      <span
                        className={`rounded-md px-2 py-0.5 text-xs font-semibold ${
                          item.status === 'Published'
                            ? 'bg-emerald-50 text-emerald-700'
                            : item.status === 'Draft'
                              ? 'bg-amber-50 text-amber-700'
                              : 'bg-stone-100 text-stone-700'
                        }`}
                      >
                        {item.status}
                      </span>
                    </td>
                    <td className="flex flex-wrap gap-3 py-3">
                      <Link
                        to={`/manage/destinations/${item.id}/edit`}
                        className="font-medium text-brand-green hover:underline"
                      >
                        Edit / Photos
                      </Link>

                      {item.status === 'Published' ? (
                        <>
                          <Link
                            to={`/destinations/${item.slug}`}
                            className="font-medium text-stone-700 hover:underline"
                          >
                            View
                          </Link>
                          <button
                            type="button"
                            disabled={statusMutation.isPending}
                            onClick={() => statusMutation.mutate({ id: item.id, status: 'Draft' })}
                            className="font-medium text-amber-700 hover:underline"
                          >
                            Unpublish
                          </button>
                        </>
                      ) : (
                        <button
                          type="button"
                          disabled={statusMutation.isPending}
                          onClick={() => statusMutation.mutate({ id: item.id, status: 'Published' })}
                          className="font-medium text-emerald-700 hover:underline"
                        >
                          Publish
                        </button>
                      )}

                      <button
                        type="button"
                        disabled={deleteMutation.isPending}
                        onClick={() => deleteMutation.mutate(item.id)}
                        className="font-medium text-red-700 hover:underline"
                      >
                        Delete
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
