import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate, useParams } from 'react-router-dom';
import DestinationForm from './DestinationForm';
import { destinationsApi } from '../destinations/destinationsApi';
import { mediaApi } from '../destinations/mediaApi';
import { resolveMediaUrl } from '../../services/apiClient';

export default function EditDestinationPage() {
  const { id } = useParams();
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const [formError, setFormError] = useState('');
  const [selectedFile, setSelectedFile] = useState(null);
  const [altText, setAltText] = useState('');
  const [isCover, setIsCover] = useState(false);
  const [mediaError, setMediaError] = useState('');

  const { data: categories = [] } = useQuery({
    queryKey: ['categories'],
    queryFn: destinationsApi.getCategories
  });

  const { data: regions = [] } = useQuery({
    queryKey: ['regions'],
    queryFn: destinationsApi.getRegions
  });

  const { data: destination, isLoading, isError, error } = useQuery({
    queryKey: ['admin-destination', id],
    queryFn: () => destinationsApi.getAdminById(id)
  });

  const { data: mediaList = [], isLoading: mediaLoading } = useQuery({
    queryKey: ['destination-media', id],
    queryFn: () => mediaApi.getByOwner('Destination', id),
    enabled: Boolean(id)
  });

  const updateMutation = useMutation({
    mutationFn: (payload) => destinationsApi.update(id, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-destination', id] });
      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['admin-overview'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });
      setFormError('');
    },
    onError: (err) => {
      setFormError(err.message || 'Failed to update destination.');
    }
  });

  const statusMutation = useMutation({
    mutationFn: (status) => destinationsApi.updateStatus(id, status),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-destination', id] });
      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['admin-overview'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });
    }
  });

  const deleteDestinationMutation = useMutation({
    mutationFn: () => destinationsApi.remove(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['admin-overview'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });
      navigate('/manage', { replace: true });
    }
  });

  const uploadMediaMutation = useMutation({
    mutationFn: () =>
      mediaApi.upload({
        file: selectedFile,
        ownerType: 'Destination',
        ownerId: id,
        altText,
        isCover
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['destination-media', id] });
      queryClient.invalidateQueries({ queryKey: ['admin-destination', id] });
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
      queryClient.invalidateQueries({ queryKey: ['destination-media', id] });
      queryClient.invalidateQueries({ queryKey: ['admin-destination', id] });
      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });
    }
  });

  const deleteMediaMutation = useMutation({
    mutationFn: (mediaId) => mediaApi.remove(mediaId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['destination-media', id] });
      queryClient.invalidateQueries({ queryKey: ['admin-destination', id] });
      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });
    }
  });

  if (isLoading) {
    return (
      <div className="mx-auto max-w-4xl px-4 py-10">
        <p className="text-sm text-stone-600">Loading destination...</p>
      </div>
    );
  }

  if (isError || !destination) {
    return (
      <div className="mx-auto max-w-3xl px-4 py-12">
        <div className="rounded-xl border border-stone-200 bg-white p-8">
          <h1 className="text-xl font-bold text-stone-900">Destination Not Found</h1>
          <p className="mt-2 text-sm text-stone-600">{error?.message || 'Unable to load destination.'}</p>
          <Link
            to="/manage"
            className="mt-6 inline-block rounded-lg bg-brand-green px-4 py-2 text-sm font-medium text-white"
          >
            Back to Dashboard
          </Link>
        </div>
      </div>
    );
  }

  const initialValues = {
    name: destination.name,
    slug: destination.slug,
    summary: destination.summary,
    description: destination.description,
    regionId: destination.regionId,
    categoryId: destination.categoryId,
    city: destination.city || '',
    address: destination.address || '',
    latitude: String(destination.latitude),
    longitude: String(destination.longitude),
    bestTimeToVisit: destination.bestTimeToVisit,
    entryFeeInfo: destination.entryFeeInfo || '',
    visitDurationHours: destination.visitDurationHours ? String(destination.visitDurationHours) : '',
    elevationM: destination.elevationM !== null && destination.elevationM !== undefined ? String(destination.elevationM) : '',
    coverImageUrl: destination.images?.[0]?.url || '',
    coverImageAlt: destination.images?.[0]?.altText || '',
    activitiesText: (destination.activities || []).join(', '),
    status: destination.status
  };

  function handleUploadSubmit(event) {
    event.preventDefault();
    setMediaError('');
    if (!selectedFile) {
      setMediaError('Please select an image file first.');
      return;
    }
    uploadMediaMutation.mutate();
  }

  return (
    <div className="mx-auto max-w-5xl space-y-8 px-4 py-10">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <Link to="/manage" className="text-sm font-medium text-brand-green hover:underline">
            Back to Dashboard
          </Link>
          <div className="mt-2 flex flex-wrap items-center gap-3">
            <h1 className="text-2xl font-bold text-stone-900">{destination.name}</h1>
            <span className="rounded-md bg-brand-cream px-2.5 py-1 text-xs font-semibold text-brand-green">
              {destination.status}
            </span>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          {destination.status === 'Published' ? (
            <>
              <Link
                to={`/destinations/${destination.slug}`}
                className="rounded-lg border border-stone-300 px-3 py-2 text-xs font-semibold text-stone-700 hover:bg-stone-50"
              >
                View Public Page
              </Link>
              <button
                type="button"
                disabled={statusMutation.isPending}
                onClick={() => statusMutation.mutate('Draft')}
                className="rounded-lg border border-stone-300 px-3 py-2 text-xs font-semibold text-stone-700 hover:bg-stone-50"
              >
                Move to Draft
              </button>
            </>
          ) : (
            <button
              type="button"
              disabled={statusMutation.isPending}
              onClick={() => statusMutation.mutate('Published')}
              className="rounded-lg bg-brand-gold px-4 py-2 text-xs font-semibold text-stone-950 hover:opacity-90"
            >
              Publish Now
            </button>
          )}

          <button
            type="button"
            disabled={deleteDestinationMutation.isPending}
            onClick={() => deleteDestinationMutation.mutate()}
            className="rounded-lg border border-red-200 px-3 py-2 text-xs font-semibold text-red-700 hover:bg-red-50"
          >
            Delete
          </button>
        </div>
      </div>

      <div className="rounded-xl border border-stone-200 bg-white p-8">
        <h2 className="mb-4 text-lg font-bold text-stone-900">Destination Details</h2>
        {updateMutation.isSuccess && (
          <div className="mb-4 rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-2.5 text-sm text-emerald-800">
            Destination updated successfully.
          </div>
        )}
        <DestinationForm
          initialValues={initialValues}
          regions={regions}
          categories={categories}
          isSaving={updateMutation.isPending}
          error={formError}
          onSubmit={(payload) => updateMutation.mutate(payload)}
        />
      </div>

      <div className="rounded-xl border border-stone-200 bg-white p-8">
        <h2 className="text-lg font-bold text-stone-900">Photos and Image Gallery</h2>
        <p className="mt-1 text-sm text-stone-600">
          Upload JPG, PNG, or WebP images up to 5 MB.
        </p>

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
          <p className="mt-6 text-sm text-stone-600">No photos uploaded yet.</p>
        ) : (
          <div className="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {mediaList.map((item) => (
              <div key={item.id} className="overflow-hidden rounded-lg border border-stone-200 bg-white">
                <img
                  src={resolveMediaUrl(item.url)}
                  alt={item.altText || destination.name}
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
    </div>
  );
}
