import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { tripsApi } from './tripsApi';
import TripItineraryMap, { getTripTargetPath } from './TripItineraryMap';
import { resolveMediaUrl } from '../../services/apiClient';

function TripItemRow({
  item,
  index,
  total,
  days,
  tripId,
  onMove,
  onDragStart,
  onDropOnItem,
  onUpdated,
  onDeleted
}) {
  const [editing, setEditing] = useState(false);
  const [startTime, setStartTime] = useState(item.startTime || '');
  const [notes, setNotes] = useState(item.notes || '');
  const [targetDayId, setTargetDayId] = useState(item.tripDayId);
  const [saveError, setSaveError] = useState('');

  useEffect(() => {
    setStartTime(item.startTime || '');
    setNotes(item.notes || '');
    setTargetDayId(item.tripDayId);
  }, [item]);

  const updateMutation = useMutation({
    mutationFn: (payload) => tripsApi.updateItem(tripId, item.id, payload),
    onSuccess: () => {
      setEditing(false);
      setSaveError('');
      onUpdated();
    },
    onError: (err) => {
      setSaveError(err.message || 'Could not update item.');
    }
  });

  const deleteMutation = useMutation({
    mutationFn: () => tripsApi.deleteItem(tripId, item.id),
    onSuccess: () => {
      onDeleted();
    }
  });

  const imageSrc = resolveMediaUrl(item.imageUrl);

  function handleSave(event) {
    event.preventDefault();
    setSaveError('');
    updateMutation.mutate({
      tripDayId: targetDayId,
      startTime: startTime.trim() || null,
      notes: notes.trim() || null
    });
  }

  return (
    <div
      draggable
      onDragStart={() => onDragStart(item.id)}
      onDragOver={(e) => e.preventDefault()}
      onDrop={() => onDropOnItem(item.id)}
      className="rounded-lg border border-stone-200 bg-stone-50 p-3.5 transition hover:border-brand-gold"
    >
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex min-w-0 flex-1 items-start gap-3">
          {imageSrc ? (
            <img
              src={imageSrc}
              alt={item.imageAlt || item.title}
              className="h-14 w-16 shrink-0 rounded-md object-cover"
            />
          ) : (
            <div className="flex h-14 w-16 shrink-0 items-center justify-center rounded-md bg-brand-green text-xs font-semibold text-white">
              {index + 1}
            </div>
          )}

          <div className="min-w-0 flex-1">
            <div className="flex flex-wrap items-center gap-2 text-[11px] font-semibold uppercase tracking-wide">
              <span className="rounded bg-white px-2 py-0.5 text-brand-earth">
                {item.targetType}
              </span>
              {item.startTime && (
                <span className="rounded bg-brand-cream px-2 py-0.5 text-brand-green">
                  {item.startTime}
                </span>
              )}
            </div>

            <Link
              to={getTripTargetPath(item.targetType, item.slug)}
              className="mt-1 block truncate text-sm font-bold text-stone-900 hover:text-brand-green"
            >
              {item.title}
            </Link>

            {item.subtitle && (
              <p className="truncate text-xs text-stone-500">{item.subtitle}</p>
            )}

            {item.notes && !editing && (
              <p className="mt-1.5 text-xs text-stone-700">{item.notes}</p>
            )}
          </div>
        </div>

        <div className="flex shrink-0 flex-wrap items-center gap-1.5">
          <button
            type="button"
            onClick={() => onMove(index, index - 1)}
            disabled={index === 0}
            className="rounded border border-stone-200 bg-white px-2 py-1 text-xs font-medium text-stone-700 hover:bg-stone-100 disabled:opacity-40"
          >
            Up
          </button>
          <button
            type="button"
            onClick={() => onMove(index, index + 1)}
            disabled={index === total - 1}
            className="rounded border border-stone-200 bg-white px-2 py-1 text-xs font-medium text-stone-700 hover:bg-stone-100 disabled:opacity-40"
          >
            Down
          </button>
          <button
            type="button"
            onClick={() => setEditing((prev) => !prev)}
            className="rounded border border-stone-200 bg-white px-2 py-1 text-xs font-medium text-brand-green hover:bg-stone-100"
          >
            {editing ? 'Close' : 'Edit'}
          </button>
          <button
            type="button"
            onClick={() => deleteMutation.mutate()}
            disabled={deleteMutation.isPending}
            className="rounded border border-stone-200 bg-white px-2 py-1 text-xs font-medium text-red-700 hover:bg-red-50 disabled:opacity-40"
          >
            Remove
          </button>
        </div>
      </div>

      {editing && (
        <form onSubmit={handleSave} className="mt-3 grid gap-3 border-t border-stone-200 pt-3 sm:grid-cols-3">
          <div>
            <label className="block text-[11px] font-semibold uppercase text-stone-600">
              Time
            </label>
            <input
              type="time"
              value={startTime}
              onChange={(e) => setStartTime(e.target.value)}
              className="mt-1 w-full rounded border border-stone-300 bg-white px-2.5 py-1.5 text-xs focus:border-brand-green focus:outline-none"
            />
          </div>

          <div>
            <label className="block text-[11px] font-semibold uppercase text-stone-600">
              Move to Day
            </label>
            <select
              value={targetDayId}
              onChange={(e) => setTargetDayId(e.target.value)}
              className="mt-1 w-full rounded border border-stone-300 bg-white px-2.5 py-1.5 text-xs focus:border-brand-green focus:outline-none"
            >
              {days.map((d) => (
                <option key={d.id} value={d.id}>
                  Day {d.dayNumber}{d.title && d.title !== `Day ${d.dayNumber}` ? ` - ${d.title}` : ''}
                </option>
              ))}
            </select>
          </div>

          <div>
            <label className="block text-[11px] font-semibold uppercase text-stone-600">
              Notes
            </label>
            <input
              type="text"
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              placeholder="Ticket info, pickup note..."
              className="mt-1 w-full rounded border border-stone-300 bg-white px-2.5 py-1.5 text-xs focus:border-brand-green focus:outline-none"
            />
          </div>

          {saveError && (
            <p className="sm:col-span-3 text-xs text-red-700">{saveError}</p>
          )}

          <div className="sm:col-span-3 flex justify-end gap-2">
            <button
              type="submit"
              disabled={updateMutation.isPending}
              className="rounded bg-brand-green px-3 py-1.5 text-xs font-semibold text-white hover:opacity-90 disabled:opacity-60"
            >
              {updateMutation.isPending ? 'Saving...' : 'Save Item'}
            </button>
          </div>
        </form>
      )}
    </div>
  );
}

function TripDayColumn({ day, days, tripId, canDeleteDay, onRefresh }) {
  const [editingTitle, setEditingTitle] = useState(false);
  const [dayTitle, setDayTitle] = useState(day.title || '');
  const [draggedItemId, setDraggedItemId] = useState(null);

  useEffect(() => {
    setDayTitle(day.title || '');
  }, [day.title]);

  const updateDayMutation = useMutation({
    mutationFn: (payload) => tripsApi.updateDay(tripId, day.id, payload),
    onSuccess: () => {
      setEditingTitle(false);
      onRefresh();
    }
  });

  const deleteDayMutation = useMutation({
    mutationFn: () => tripsApi.deleteDay(tripId, day.id),
    onSuccess: () => {
      onRefresh();
    }
  });

  const reorderMutation = useMutation({
    mutationFn: (itemIds) => tripsApi.reorderDayItems(tripId, day.id, itemIds),
    onSuccess: () => {
      onRefresh();
    }
  });

  function handleMove(fromIndex, toIndex) {
    const items = [...(day.items || [])];
    if (toIndex < 0 || toIndex >= items.length || fromIndex === toIndex) {
      return;
    }
    const [moved] = items.splice(fromIndex, 1);
    items.splice(toIndex, 0, moved);
    reorderMutation.mutate(items.map((item) => item.id));
  }

  function handleDropOnItem(targetItemId) {
    if (!draggedItemId || draggedItemId === targetItemId) {
      return;
    }
    const items = [...(day.items || [])];
    const fromIndex = items.findIndex((i) => i.id === draggedItemId);
    const toIndex = items.findIndex((i) => i.id === targetItemId);
    if (fromIndex === -1 || toIndex === -1) {
      return;
    }
    const [moved] = items.splice(fromIndex, 1);
    items.splice(toIndex, 0, moved);
    setDraggedItemId(null);
    reorderMutation.mutate(items.map((item) => item.id));
  }

  return (
    <section className="rounded-xl border border-stone-200 bg-white p-5">
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-stone-100 pb-3">
        {editingTitle ? (
          <form
            onSubmit={(e) => {
              e.preventDefault();
              updateDayMutation.mutate({ title: dayTitle.trim() || null });
            }}
            className="flex flex-1 flex-wrap items-center gap-2"
          >
            <span className="text-xs font-bold uppercase text-brand-earth">Day {day.dayNumber}</span>
            <input
              type="text"
              value={dayTitle}
              onChange={(e) => setDayTitle(e.target.value)}
              placeholder={`Day ${day.dayNumber}`}
              className="flex-1 rounded border border-stone-300 px-2.5 py-1 text-sm focus:border-brand-green focus:outline-none"
            />
            <button
              type="submit"
              disabled={updateDayMutation.isPending}
              className="rounded bg-brand-green px-3 py-1 text-xs font-semibold text-white"
            >
              Save
            </button>
            <button
              type="button"
              onClick={() => setEditingTitle(false)}
              className="rounded border border-stone-200 px-2.5 py-1 text-xs text-stone-600"
            >
              Cancel
            </button>
          </form>
        ) : (
          <div>
            <span className="text-xs font-bold uppercase tracking-wide text-brand-earth">
              Day {day.dayNumber}
            </span>
            <h3 className="text-base font-bold text-stone-900">
              {day.title || `Day ${day.dayNumber}`}
            </h3>
          </div>
        )}

        {!editingTitle && (
          <div className="flex items-center gap-2">
            <button
              type="button"
              onClick={() => setEditingTitle(true)}
              className="text-xs font-semibold text-brand-green hover:underline"
            >
              Rename
            </button>
            {canDeleteDay && (
              <button
                type="button"
                onClick={() => deleteDayMutation.mutate()}
                disabled={deleteDayMutation.isPending}
                className="text-xs font-medium text-red-700 hover:underline disabled:opacity-50"
              >
                Delete Day
              </button>
            )}
          </div>
        )}
      </div>

      {(!day.items || day.items.length === 0) ? (
        <p className="mt-4 rounded-lg border border-dashed border-stone-200 p-4 text-center text-xs text-stone-500">
          No stops scheduled for Day {day.dayNumber}. Open any destination, accommodation, restaurant, or food page and click Add to Trip.
        </p>
      ) : (
        <div className="mt-4 space-y-3">
          {day.items.map((item, index) => (
            <TripItemRow
              key={item.id}
              item={item}
              index={index}
              total={day.items.length}
              days={days}
              tripId={tripId}
              onMove={handleMove}
              onDragStart={setDraggedItemId}
              onDropOnItem={handleDropOnItem}
              onUpdated={onRefresh}
              onDeleted={onRefresh}
            />
          ))}
        </div>
      )}
    </section>
  );
}

export default function TripPlannerPage() {
  const { id } = useParams();
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const [editingMeta, setEditingMeta] = useState(false);
  const [title, setTitle] = useState('');
  const [startDate, setStartDate] = useState('');
  const [endDate, setEndDate] = useState('');
  const [notes, setNotes] = useState('');
  const [metaError, setMetaError] = useState('');
  const [copiedLink, setCopiedLink] = useState(false);
  const [showMap, setShowMap] = useState(true);

  const { data: trip, isLoading, isError, error } = useQuery({
    queryKey: ['trip', id],
    queryFn: () => tripsApi.getTripById(id)
  });

  useEffect(() => {
    if (trip) {
      setTitle(trip.title || '');
      setStartDate(trip.startDate || '');
      setEndDate(trip.endDate || '');
      setNotes(trip.notes || '');
    }
  }, [trip]);

  function refreshTrip() {
    queryClient.invalidateQueries({ queryKey: ['trip', id] });
    queryClient.invalidateQueries({ queryKey: ['trips'] });
  }

  const updateMetaMutation = useMutation({
    mutationFn: (payload) => tripsApi.updateTrip(id, payload),
    onSuccess: () => {
      setEditingMeta(false);
      setMetaError('');
      refreshTrip();
    },
    onError: (err) => {
      setMetaError(err.message || 'Could not update trip details.');
    }
  });

  const shareMutation = useMutation({
    mutationFn: (payload) => tripsApi.updateShare(id, payload),
    onSuccess: () => {
      refreshTrip();
    }
  });

  const addDayMutation = useMutation({
    mutationFn: () => tripsApi.addDay(id, {}),
    onSuccess: () => {
      refreshTrip();
    }
  });

  const deleteTripMutation = useMutation({
    mutationFn: () => tripsApi.deleteTrip(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['trips'] });
      navigate('/trips');
    }
  });

  if (isLoading) {
    return (
      <div className="mx-auto max-w-6xl px-4 py-10">
        <div className="h-48 animate-pulse rounded-xl bg-stone-200" />
      </div>
    );
  }

  if (isError || !trip) {
    return (
      <div className="mx-auto max-w-3xl px-4 py-12">
        <div className="rounded-xl border border-stone-200 bg-white p-8">
          <h1 className="text-2xl font-bold text-stone-900">Trip Not Found</h1>
          <p className="mt-2 text-sm text-stone-600">{error?.message || 'Unable to load this trip.'}</p>
          <Link
            to="/trips"
            className="mt-6 inline-block rounded-lg bg-brand-green px-4 py-2 text-sm font-medium text-white"
          >
            Back to Trips
          </Link>
        </div>
      </div>
    );
  }

  const shareUrl = trip.isPublic && trip.shareToken
    ? `${window.location.origin}/trips/shared/${trip.shareToken}`
    : '';

  function handleSaveMeta(event) {
    event.preventDefault();
    setMetaError('');
    if (!title.trim()) {
      setMetaError('Trip title is required.');
      return;
    }
    if (startDate && endDate && endDate < startDate) {
      setMetaError('End date must be on or after start date.');
      return;
    }
    updateMetaMutation.mutate({
      title: title.trim(),
      startDate: startDate || null,
      endDate: endDate || null,
      notes: notes.trim() || null,
      isPublic: trip.isPublic
    });
  }

  function handleCopyLink() {
    if (!shareUrl || !navigator.clipboard) {
      return;
    }
    navigator.clipboard.writeText(shareUrl);
    setCopiedLink(true);
    setTimeout(() => setCopiedLink(false), 2000);
  }

  return (
    <div className="mx-auto max-w-6xl px-4 py-10">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Link to="/trips" className="text-sm font-medium text-brand-green hover:underline">
          Back to My Trips
        </Link>
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => setShowMap((prev) => !prev)}
            className="rounded-lg border border-stone-200 bg-white px-3.5 py-1.5 text-xs font-semibold text-stone-700 hover:border-brand-green"
          >
            {showMap ? 'Hide Map' : 'Show Itinerary Map'}
          </button>
          <button
            type="button"
            onClick={() => addDayMutation.mutate()}
            disabled={addDayMutation.isPending}
            className="rounded-lg bg-brand-green px-3.5 py-1.5 text-xs font-semibold text-white hover:opacity-90 disabled:opacity-60"
          >
            {addDayMutation.isPending ? 'Adding Day...' : 'Add Day'}
          </button>
        </div>
      </div>

      <section className="mt-4 rounded-xl border border-stone-200 bg-white p-6">
        {editingMeta ? (
          <form onSubmit={handleSaveMeta} className="grid gap-4 sm:grid-cols-2">
            <div className="sm:col-span-2">
              <label className="block text-xs font-semibold uppercase text-stone-600">Title</label>
              <input
                type="text"
                value={title}
                onChange={(e) => setTitle(e.target.value)}
                className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
              />
            </div>
            <div>
              <label className="block text-xs font-semibold uppercase text-stone-600">Start Date</label>
              <input
                type="date"
                value={startDate}
                onChange={(e) => setStartDate(e.target.value)}
                className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
              />
            </div>
            <div>
              <label className="block text-xs font-semibold uppercase text-stone-600">End Date</label>
              <input
                type="date"
                value={endDate}
                onChange={(e) => setEndDate(e.target.value)}
                className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
              />
            </div>
            <div className="sm:col-span-2">
              <label className="block text-xs font-semibold uppercase text-stone-600">Notes</label>
              <textarea
                rows={2}
                value={notes}
                onChange={(e) => setNotes(e.target.value)}
                className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
              />
            </div>
            {metaError && <p className="sm:col-span-2 text-sm text-red-700">{metaError}</p>}
            <div className="sm:col-span-2 flex gap-2">
              <button
                type="submit"
                disabled={updateMetaMutation.isPending}
                className="rounded-lg bg-brand-green px-4 py-2 text-xs font-semibold text-white"
              >
                {updateMetaMutation.isPending ? 'Saving...' : 'Save Changes'}
              </button>
              <button
                type="button"
                onClick={() => setEditingMeta(false)}
                className="rounded-lg border border-stone-200 px-4 py-2 text-xs font-medium text-stone-700"
              >
                Cancel
              </button>
            </div>
          </form>
        ) : (
          <div className="flex flex-wrap items-start justify-between gap-4">
            <div>
              <h1 className="text-2xl font-bold text-stone-900">{trip.title}</h1>
              {(trip.startDate || trip.endDate) && (
                <p className="mt-1 text-sm font-medium text-stone-500">
                  {trip.startDate || 'Flexible'} to {trip.endDate || 'Flexible'}
                </p>
              )}
              {trip.notes && <p className="mt-2 text-sm text-stone-700">{trip.notes}</p>}
            </div>

            <div className="flex flex-wrap items-center gap-2">
              <button
                type="button"
                onClick={() => setEditingMeta(true)}
                className="rounded-lg border border-stone-200 px-3 py-1.5 text-xs font-semibold text-stone-700 hover:border-brand-green"
              >
                Edit Trip Details
              </button>
              <button
                type="button"
                onClick={() => deleteTripMutation.mutate()}
                disabled={deleteTripMutation.isPending}
                className="rounded-lg border border-red-200 px-3 py-1.5 text-xs font-semibold text-red-700 hover:bg-red-50"
              >
                Delete Trip
              </button>
            </div>
          </div>
        )}

        <div className="mt-5 border-t border-stone-100 pt-4">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div>
              <p className="text-xs font-bold uppercase tracking-wide text-stone-700">Share Link</p>
              <p className="text-xs text-stone-500">
                Allow anyone with the link to view a read-only copy of this itinerary.
              </p>
            </div>

            <div className="flex flex-wrap items-center gap-2">
              <button
                type="button"
                onClick={() => shareMutation.mutate({ isPublic: !trip.isPublic, regenerateToken: false })}
                disabled={shareMutation.isPending}
                className={`rounded-lg px-3.5 py-1.5 text-xs font-semibold transition ${
                  trip.isPublic
                    ? 'bg-brand-gold text-stone-900'
                    : 'border border-stone-200 bg-white text-stone-700 hover:border-brand-green'
                }`}
              >
                {trip.isPublic ? 'Sharing Enabled (Disable)' : 'Enable Share Link'}
              </button>

              {trip.isPublic && (
                <button
                  type="button"
                  onClick={() => shareMutation.mutate({ isPublic: true, regenerateToken: true })}
                  disabled={shareMutation.isPending}
                  className="rounded-lg border border-stone-200 bg-white px-3 py-1.5 text-xs font-medium text-stone-700 hover:border-brand-green"
                >
                  New Link
                </button>
              )}
            </div>
          </div>

          {shareUrl && (
            <div className="mt-3 flex flex-wrap items-center gap-2 rounded-lg bg-stone-50 p-2.5">
              <input
                type="text"
                readOnly
                value={shareUrl}
                className="min-w-0 flex-1 bg-transparent font-mono text-xs text-stone-700 focus:outline-none"
              />
              <button
                type="button"
                onClick={handleCopyLink}
                className="rounded bg-brand-green px-3 py-1 text-xs font-semibold text-white"
              >
                {copiedLink ? 'Copied' : 'Copy Link'}
              </button>
              <Link
                to={`/trips/shared/${trip.shareToken}`}
                className="rounded border border-stone-200 bg-white px-3 py-1 text-xs font-semibold text-brand-green hover:underline"
              >
                Preview
              </Link>
            </div>
          )}
        </div>
      </section>

      {showMap && (
        <div className="mt-6">
          <TripItineraryMap days={trip.days || []} />
        </div>
      )}

      <div className="mt-6 space-y-5">
        {(trip.days || []).map((day) => (
          <TripDayColumn
            key={day.id}
            day={day}
            days={trip.days || []}
            tripId={trip.id}
            canDeleteDay={(trip.days || []).length > 1}
            onRefresh={refreshTrip}
          />
        ))}
      </div>
    </div>
  );
}
