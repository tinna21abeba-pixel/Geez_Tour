import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { apiClient, resolveMediaUrl } from '../../services/apiClient';
import { destinationsApi } from '../destinations/destinationsApi';
import { mediaApi } from '../destinations/mediaApi';

const EMPTY_FORM = {
  name: '',
  slug: '',
  summary: '',
  description: '',
  regionId: '',
  categoryId: '',
  city: '',
  address: '',
  latitude: '9.0300',
  longitude: '38.7400',
  bestTimeToVisit: 'October to March',
  entryFeeInfo: '',
  visitDurationHours: '4',
  elevationM: '',
  coverImageUrl: '',
  coverImageAlt: '',
  activitiesText: '',
  status: 'Published'
};

export default function ManageContentPage() {
  const queryClient = useQueryClient();
  const [editingId, setEditingId] = useState(null);
  const [mediaTarget, setMediaTarget] = useState(null);
  const [selectedFile, setSelectedFile] = useState(null);
  const [altText, setAltText] = useState('');
  const [isCover, setIsCover] = useState(false);
  const [mediaError, setMediaError] = useState('');
  const [form, setForm] = useState(EMPTY_FORM);
  const [formError, setFormError] = useState('');

  const { data: overview } = useQuery({
    queryKey: ['admin-overview'],
    queryFn: () => apiClient.get('/admin/overview')
  });

  const { data: categories = [] } = useQuery({
    queryKey: ['categories'],
    queryFn: destinationsApi.getCategories
  });

  const { data: regions = [] } = useQuery({
    queryKey: ['regions'],
    queryFn: destinationsApi.getRegions
  });

  const { data: destinationsPage, isLoading } = useQuery({
    queryKey: ['admin-destinations'],
    queryFn: () => destinationsApi.getAdminDestinations({ page: 1, pageSize: 50 })
  });

  const { data: mediaList = [], isLoading: mediaLoading } = useQuery({
    queryKey: ['destination-media', mediaTarget?.id],
    queryFn: () => mediaApi.getByOwner('Destination', mediaTarget.id),
    enabled: Boolean(mediaTarget?.id)
  });

  const saveMutation = useMutation({
    mutationFn: (payload) =>
      editingId
        ? destinationsApi.update(editingId, payload)
        : destinationsApi.create(payload),
    onSuccess: (saved) => {
      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });
      setMediaTarget({ id: saved.id, name: saved.name });
      resetForm();
    },
    onError: (err) => {
      setFormError(err.message || 'Failed to save destination.');
    }
  });

  const deleteMutation = useMutation({
    mutationFn: (id) => destinationsApi.remove(id),
    onSuccess: (_, deletedId) => {
      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });
      if (mediaTarget?.id === deletedId) {
        setMediaTarget(null);
      }
    }
  });

  const uploadMediaMutation = useMutation({
    mutationFn: () =>
      mediaApi.upload({
        file: selectedFile,
        ownerType: 'Destination',
        ownerId: mediaTarget.id,
        altText,
        isCover
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['destination-media', mediaTarget?.id] });
      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });
      setSelectedFile(null);
      setAltText('');
      setIsCover(false);
      setMediaError('');
    },
    onError: (err) => {
      setMediaError(err.message || 'Failed to upload image.');
    }
  });

  const setCoverMutation = useMutation({
    mutationFn: (mediaId) => mediaApi.setCover(mediaId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['destination-media', mediaTarget?.id] });
      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });
    }
  });

  const deleteMediaMutation = useMutation({
    mutationFn: (mediaId) => mediaApi.remove(mediaId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['destination-media', mediaTarget?.id] });
      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });
    }
  });

  function resetForm() {
    setEditingId(null);
    setForm(EMPTY_FORM);
    setFormError('');
  }

  async function startEdit(id) {
    setFormError('');
    const detail = await destinationsApi.getAdminById(id);
    setEditingId(detail.id);
    setMediaTarget({ id: detail.id, name: detail.name });
    setForm({
      name: detail.name,
      slug: detail.slug,
      summary: detail.summary,
      description: detail.description,
      regionId: detail.regionId,
      categoryId: detail.categoryId,
      city: detail.city || '',
      address: detail.address || '',
      latitude: String(detail.latitude),
      longitude: String(detail.longitude),
      bestTimeToVisit: detail.bestTimeToVisit,
      entryFeeInfo: detail.entryFeeInfo || '',
      visitDurationHours: detail.visitDurationHours ? String(detail.visitDurationHours) : '',
      elevationM: detail.elevationM !== null && detail.elevationM !== undefined ? String(detail.elevationM) : '',
      coverImageUrl: detail.images?.[0]?.url || '',
      coverImageAlt: detail.images?.[0]?.altText || '',
      activitiesText: (detail.activities || []).join(', '),
      status: detail.status
    });
  }

  function handleSubmit(event) {
    event.preventDefault();
    setFormError('');

    const payload = {
      name: form.name,
      slug: form.slug || null,
      summary: form.summary,
      description: form.description,
      regionId: form.regionId || regions[0]?.id,
      categoryId: form.categoryId || categories[0]?.id,
      city: form.city || null,
      address: form.address || null,
      latitude: Number(form.latitude),
      longitude: Number(form.longitude),
      bestTimeToVisit: form.bestTimeToVisit,
      entryFeeInfo: form.entryFeeInfo || null,
      visitDurationHours: form.visitDurationHours ? Number(form.visitDurationHours) : null,
      elevationM: form.elevationM ? Number(form.elevationM) : null,
      coverImageUrl: form.coverImageUrl || null,
      coverImageAlt: form.coverImageAlt || null,
      activities: form.activitiesText
        .split(',')
        .map((item) => item.trim())
        .filter(Boolean),
      status: form.status
    };

    saveMutation.mutate(payload);
  }

  function handleUploadSubmit(event) {
    event.preventDefault();
    setMediaError('');
    if (!selectedFile) {
      setMediaError('Please select an image file first.');
      return;
    }
    uploadMediaMutation.mutate();
  }

  const destinations = destinationsPage?.items || [];

  return (
    <div className="mx-auto max-w-6xl space-y-8 px-4 py-10">
      <div className="rounded-xl border border-stone-200 bg-white p-8">
        <h1 className="text-2xl font-bold text-brand-green">Content Management</h1>
        <p className="mt-1 text-sm text-stone-600">
          Create, edit, publish, or remove destinations and manage their image galleries.
        </p>

        {overview && (
          <div className="mt-6 grid gap-4 sm:grid-cols-3">
            <div className="rounded-lg bg-stone-50 p-4">
              <p className="text-xs uppercase text-stone-500">Registered Users</p>
              <p className="mt-1 text-2xl font-bold text-stone-900">{overview.totalUsers}</p>
            </div>
            <div className="rounded-lg bg-stone-50 p-4">
              <p className="text-xs uppercase text-stone-500">Destinations</p>
              <p className="mt-1 text-2xl font-bold text-stone-900">{destinationsPage?.totalCount ?? 0}</p>
            </div>
            <div className="rounded-lg bg-stone-50 p-4">
              <p className="text-xs uppercase text-stone-500">Regions / Categories</p>
              <p className="mt-1 text-lg font-semibold text-stone-900">
                {regions.length} regions, {categories.length} categories
              </p>
            </div>
          </div>
        )}
      </div>

      {mediaTarget && (
        <div className="rounded-xl border border-stone-200 bg-white p-8">
          <div className="flex flex-wrap items-center justify-between gap-4">
            <div>
              <h2 className="text-xl font-bold text-stone-900">
                Media Gallery: {mediaTarget.name}
              </h2>
              <p className="text-sm text-stone-600">
                Upload JPG, PNG, or WebP images up to 5 MB (automatically resized when Cloudinary is configured).
              </p>
            </div>
            <button
              type="button"
              onClick={() => setMediaTarget(null)}
              className="rounded-lg border border-stone-300 px-3 py-1.5 text-xs font-semibold text-stone-700"
            >
              Close Gallery
            </button>
          </div>

          {mediaError && (
            <div className="mt-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
              {mediaError}
            </div>
          )}

          <form onSubmit={handleUploadSubmit} className="mt-6 grid gap-4 rounded-lg bg-stone-50 p-4 sm:grid-cols-4">
            <div className="sm:col-span-2">
              <label className="block text-xs font-medium uppercase text-stone-600">Image File</label>
              <input
                type="file"
                accept="image/jpeg,image/png,image/webp"
                onChange={(e) => setSelectedFile(e.target.files?.[0] || null)}
                className="mt-1 block w-full text-sm text-stone-700"
              />
            </div>

            <div>
              <label className="block text-xs font-medium uppercase text-stone-600">Alt Text</label>
              <input
                type="text"
                value={altText}
                onChange={(e) => setAltText(e.target.value)}
                placeholder="Describe this photo"
                className="mt-1 w-full rounded-lg border border-stone-300 bg-white px-3 py-1.5 text-sm"
              />
            </div>

            <div className="flex flex-col justify-between gap-2">
              <label className="flex items-center gap-2 text-xs font-medium text-stone-700">
                <input
                  type="checkbox"
                  checked={isCover}
                  onChange={(e) => setIsCover(e.target.checked)}
                />
                Set as cover image
              </label>
              <button
                type="submit"
                disabled={uploadMediaMutation.isPending}
                className="rounded-lg bg-brand-green px-4 py-2 text-sm font-semibold text-white hover:opacity-90 disabled:opacity-50"
              >
                {uploadMediaMutation.isPending ? 'Uploading...' : 'Upload Photo'}
              </button>
            </div>
          </form>

          {mediaLoading ? (
            <p className="mt-6 text-sm text-stone-600">Loading photos...</p>
          ) : mediaList.length === 0 ? (
            <p className="mt-6 text-sm text-stone-600">No photos uploaded for this destination yet.</p>
          ) : (
            <div className="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
              {mediaList.map((item) => (
                <div key={item.id} className="overflow-hidden rounded-lg border border-stone-200 bg-white">
                  <img
                    src={resolveMediaUrl(item.url)}
                    alt={item.altText || mediaTarget.name}
                    className="h-40 w-full object-cover"
                  />
                  <div className="p-3 text-xs">
                    <p className="truncate font-medium text-stone-900">{item.altText || 'Destination photo'}</p>
                    <div className="mt-2 flex items-center justify-between gap-2">
                      {item.isCover ? (
                        <span className="rounded bg-brand-cream px-2 py-0.5 font-semibold text-brand-green">
                          Cover
                        </span>
                      ) : (
                        <button
                          type="button"
                          onClick={() => setCoverMutation.mutate(item.id)}
                          className="font-semibold text-brand-green hover:underline"
                        >
                          Set Cover
                        </button>
                      )}
                      <button
                        type="button"
                        onClick={() => deleteMediaMutation.mutate(item.id)}
                        className="font-semibold text-red-700 hover:underline"
                      >
                        Delete
                      </button>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      )}

      <div className="rounded-xl border border-stone-200 bg-white p-8">
        <div className="flex items-center justify-between gap-4">
          <h2 className="text-xl font-bold text-stone-900">
            {editingId ? 'Edit Destination' : 'Add Destination'}
          </h2>
          {editingId && (
            <button
              type="button"
              onClick={resetForm}
              className="rounded-lg border border-stone-300 px-3 py-1.5 text-xs font-semibold text-stone-700"
            >
              Cancel Edit
            </button>
          )}
        </div>

        {formError && (
          <div className="mt-4 rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
            {formError}
          </div>
        )}

        <form onSubmit={handleSubmit} className="mt-6 grid gap-4 sm:grid-cols-2">
          <div>
            <label className="block text-sm font-medium text-stone-700">Name</label>
            <input
              type="text"
              required
              value={form.name}
              onChange={(e) => setForm({ ...form, name: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700">Slug (optional)</label>
            <input
              type="text"
              value={form.slug}
              onChange={(e) => setForm({ ...form, slug: e.target.value })}
              placeholder="auto-generated-if-empty"
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700">Region</label>
            <select
              required
              value={form.regionId || regions[0]?.id || ''}
              onChange={(e) => setForm({ ...form, regionId: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm"
            >
              {regions.map((r) => (
                <option key={r.id} value={r.id}>
                  {r.name}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700">Category</label>
            <select
              required
              value={form.categoryId || categories[0]?.id || ''}
              onChange={(e) => setForm({ ...form, categoryId: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm"
            >
              {categories.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name}
                </option>
              ))}
            </select>
          </div>

          <div className="sm:col-span-2">
            <label className="block text-sm font-medium text-stone-700">Summary</label>
            <input
              type="text"
              required
              maxLength={500}
              value={form.summary}
              onChange={(e) => setForm({ ...form, summary: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
            />
          </div>

          <div className="sm:col-span-2">
            <label className="block text-sm font-medium text-stone-700">Description</label>
            <textarea
              required
              rows={3}
              value={form.description}
              onChange={(e) => setForm({ ...form, description: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700">City</label>
            <input
              type="text"
              value={form.city}
              onChange={(e) => setForm({ ...form, city: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700">Best Time to Visit</label>
            <input
              type="text"
              required
              value={form.bestTimeToVisit}
              onChange={(e) => setForm({ ...form, bestTimeToVisit: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700">Latitude</label>
            <input
              type="number"
              step="any"
              required
              value={form.latitude}
              onChange={(e) => setForm({ ...form, latitude: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700">Longitude</label>
            <input
              type="number"
              step="any"
              required
              value={form.longitude}
              onChange={(e) => setForm({ ...form, longitude: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700">Visit Duration (hours)</label>
            <input
              type="number"
              step="0.5"
              value={form.visitDurationHours}
              onChange={(e) => setForm({ ...form, visitDurationHours: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700">Status</label>
            <select
              value={form.status}
              onChange={(e) => setForm({ ...form, status: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm"
            >
              <option value="Draft">Draft</option>
              <option value="Published">Published</option>
              <option value="Archived">Archived</option>
            </select>
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700">Entry Fee Info</label>
            <input
              type="text"
              value={form.entryFeeInfo}
              onChange={(e) => setForm({ ...form, entryFeeInfo: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-stone-700">Activities (comma separated)</label>
            <input
              type="text"
              value={form.activitiesText}
              onChange={(e) => setForm({ ...form, activitiesText: e.target.value })}
              placeholder="Hiking, Guided tour, Photography"
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
            />
          </div>

          <div className="sm:col-span-2">
            <label className="block text-sm font-medium text-stone-700">Cover Image URL (optional)</label>
            <input
              type="url"
              value={form.coverImageUrl}
              onChange={(e) => setForm({ ...form, coverImageUrl: e.target.value })}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
            />
          </div>

          <div className="sm:col-span-2">
            <button
              type="submit"
              disabled={saveMutation.isPending}
              className="rounded-lg bg-brand-green px-5 py-2.5 text-sm font-semibold text-white hover:opacity-90 disabled:opacity-50"
            >
              {saveMutation.isPending
                ? 'Saving...'
                : editingId
                  ? 'Update Destination'
                  : 'Create Destination'}
            </button>
          </div>
        </form>
      </div>

      <div className="rounded-xl border border-stone-200 bg-white p-8">
        <h2 className="text-xl font-bold text-stone-900">All Destinations</h2>
        {isLoading ? (
          <p className="mt-4 text-sm text-stone-600">Loading destinations...</p>
        ) : (
          <div className="mt-4 overflow-x-auto">
            <table className="w-full border-collapse text-left text-sm">
              <thead>
                <tr className="border-b border-stone-200 text-stone-500">
                  <th className="py-3 pr-4 font-medium">Name</th>
                  <th className="py-3 pr-4 font-medium">Category</th>
                  <th className="py-3 pr-4 font-medium">Region</th>
                  <th className="py-3 pr-4 font-medium">Status</th>
                  <th className="py-3 font-medium">Actions</th>
                </tr>
              </thead>
              <tbody>
                {destinations.map((item) => (
                  <tr key={item.id} className="border-b border-stone-100">
                    <td className="py-3 pr-4 font-medium text-stone-900">
                      {item.status === 'Published' ? (
                        <Link to={`/destinations/${item.slug}`} className="text-brand-green hover:underline">
                          {item.name}
                        </Link>
                      ) : (
                        item.name
                      )}
                    </td>
                    <td className="py-3 pr-4 text-stone-700">{item.category}</td>
                    <td className="py-3 pr-4 text-stone-700">{item.region}</td>
                    <td className="py-3 pr-4 font-medium text-stone-700">{item.status}</td>
                    <td className="flex flex-wrap gap-3 py-3">
                      <button
                        type="button"
                        onClick={() => setMediaTarget({ id: item.id, name: item.name })}
                        className="font-medium text-brand-earth hover:underline"
                      >
                        Photos ({item.images?.length || 0})
                      </button>
                      <button
                        type="button"
                        onClick={() => startEdit(item.id)}
                        className="font-medium text-brand-green hover:underline"
                      >
                        Edit
                      </button>
                      <button
                        type="button"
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
