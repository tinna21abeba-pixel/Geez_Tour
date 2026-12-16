import { useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate } from 'react-router-dom';
import DestinationForm from './DestinationForm';
import { destinationsApi } from '../destinations/destinationsApi';
import { mediaApi } from '../destinations/mediaApi';

export default function CreateDestinationPage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [selectedFiles, setSelectedFiles] = useState([]);
  const [error, setError] = useState('');
  const [isSaving, setIsSaving] = useState(false);

  const { data: categories = [] } = useQuery({
    queryKey: ['categories'],
    queryFn: destinationsApi.getCategories
  });

  const { data: regions = [] } = useQuery({
    queryKey: ['regions'],
    queryFn: destinationsApi.getRegions
  });

  async function handleCreate(payload) {
    setError('');
    setIsSaving(true);

    try {
      const created = await destinationsApi.create(payload);

      for (let index = 0; index < selectedFiles.length; index++) {
        await mediaApi.upload({
          file: selectedFiles[index],
          ownerType: 'Destination',
          ownerId: created.id,
          altText: created.name,
          isCover: index === 0 && !payload.coverImageUrl
        });
      }

      queryClient.invalidateQueries({ queryKey: ['admin-destinations'] });
      queryClient.invalidateQueries({ queryKey: ['admin-overview'] });
      queryClient.invalidateQueries({ queryKey: ['destinations'] });

      navigate(`/manage/destinations/${created.id}/edit`, { replace: true });
    } catch (err) {
      setError(err.message || 'Failed to create destination.');
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <div className="mx-auto max-w-4xl px-4 py-10">
      <div className="flex items-center justify-between gap-4">
        <div>
          <Link to="/manage" className="text-sm font-medium text-brand-green hover:underline">
            Back to Dashboard
          </Link>
          <h1 className="mt-2 text-2xl font-bold text-stone-900">Create Destination</h1>
        </div>
      </div>

      <div className="mt-6 rounded-xl border border-stone-200 bg-white p-8">
        <div className="mb-6 rounded-lg bg-stone-50 p-4">
          <label className="block text-sm font-medium text-stone-700">
            Upload Photos (optional, JPG/PNG/WebP up to 5 MB each)
          </label>
          <input
            type="file"
            multiple
            accept="image/jpeg,image/png,image/webp"
            onChange={(e) => setSelectedFiles(Array.from(e.target.files || []))}
            className="mt-2 block w-full text-sm text-stone-700"
          />
          {selectedFiles.length > 0 && (
            <p className="mt-2 text-xs text-stone-600">
              {selectedFiles.length} file(s) selected: {selectedFiles.map((f) => f.name).join(', ')}
            </p>
          )}
        </div>

        <DestinationForm
          regions={regions}
          categories={categories}
          isSaving={isSaving}
          error={error}
          onSubmit={handleCreate}
        />
      </div>
    </div>
  );
}
