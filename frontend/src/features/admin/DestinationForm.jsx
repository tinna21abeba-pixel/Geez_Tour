import { useEffect, useState } from 'react';

const INITIAL_VALUES = {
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
  status: 'Draft'
};

export default function DestinationForm({
  initialValues,
  regions,
  categories,
  isSaving,
  error,
  onSubmit
}) {
  const [form, setForm] = useState({ ...INITIAL_VALUES, ...initialValues });

  useEffect(() => {
    if (initialValues) {
      setForm({ ...INITIAL_VALUES, ...initialValues });
    }
  }, [initialValues]);

  function buildPayload(statusOverride) {
    return {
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
      elevationM: form.elevationM !== '' ? Number(form.elevationM) : null,
      coverImageUrl: form.coverImageUrl || null,
      coverImageAlt: form.coverImageAlt || null,
      activities: form.activitiesText
        .split(',')
        .map((item) => item.trim())
        .filter(Boolean),
      status: statusOverride || form.status
    };
  }

  function handleFormSubmit(event) {
    event.preventDefault();
    onSubmit(buildPayload());
  }

  return (
    <form onSubmit={handleFormSubmit} className="space-y-4">
      {error && (
        <div className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          {error}
        </div>
      )}

      <div className="grid gap-4 sm:grid-cols-2">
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
            rows={4}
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
          <label className="block text-sm font-medium text-stone-700">Address</label>
          <input
            type="text"
            value={form.address}
            onChange={(e) => setForm({ ...form, address: e.target.value })}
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
          <label className="block text-sm font-medium text-stone-700">Elevation (m)</label>
          <input
            type="number"
            value={form.elevationM}
            onChange={(e) => setForm({ ...form, elevationM: e.target.value })}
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

        <div className="sm:col-span-2">
          <label className="block text-sm font-medium text-stone-700">Entry Fee Info</label>
          <input
            type="text"
            value={form.entryFeeInfo}
            onChange={(e) => setForm({ ...form, entryFeeInfo: e.target.value })}
            className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm"
          />
        </div>

        <div className="sm:col-span-2">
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
      </div>

      <div className="flex flex-wrap items-center gap-3 pt-2">
        <button
          type="submit"
          disabled={isSaving}
          className="rounded-lg bg-brand-green px-5 py-2.5 text-sm font-semibold text-white hover:opacity-90 disabled:opacity-50"
        >
          {isSaving ? 'Saving...' : 'Save Changes'}
        </button>

        <button
          type="button"
          disabled={isSaving}
          onClick={() => onSubmit(buildPayload('Draft'))}
          className="rounded-lg border border-stone-300 px-4 py-2.5 text-sm font-semibold text-stone-700 hover:bg-stone-50 disabled:opacity-50"
        >
          Save as Draft
        </button>

        <button
          type="button"
          disabled={isSaving}
          onClick={() => onSubmit(buildPayload('Published'))}
          className="rounded-lg bg-brand-gold px-4 py-2.5 text-sm font-semibold text-stone-950 hover:opacity-90 disabled:opacity-50"
        >
          Save and Publish
        </button>
      </div>
    </form>
  );
}
