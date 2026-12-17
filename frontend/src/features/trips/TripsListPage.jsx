import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate } from 'react-router-dom';
import { tripsApi } from './tripsApi';

export default function TripsListPage() {
  const queryClient = useQueryClient();
  const navigate = useNavigate();

  const [title, setTitle] = useState('');
  const [startDate, setStartDate] = useState('');
  const [endDate, setEndDate] = useState('');
  const [initialDays, setInitialDays] = useState('3');
  const [notes, setNotes] = useState('');
  const [formError, setFormError] = useState('');

  const { data: trips = [], isLoading, isError, error } = useQuery({
    queryKey: ['trips'],
    queryFn: () => tripsApi.getMyTrips()
  });

  const createMutation = useMutation({
    mutationFn: (payload) => tripsApi.createTrip(payload),
    onSuccess: (created) => {
      queryClient.invalidateQueries({ queryKey: ['trips'] });
      navigate(`/trips/${created.id}`);
    },
    onError: (err) => {
      setFormError(err.message || 'Could not create trip.');
    }
  });

  const deleteMutation = useMutation({
    mutationFn: (id) => tripsApi.deleteTrip(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['trips'] });
    }
  });

  function handleCreate(event) {
    event.preventDefault();
    setFormError('');

    if (!title.trim()) {
      setFormError('Trip title is required.');
      return;
    }

    if (startDate && endDate && endDate < startDate) {
      setFormError('End date must be on or after the start date.');
      return;
    }

    createMutation.mutate({
      title: title.trim(),
      startDate: startDate || null,
      endDate: endDate || null,
      notes: notes.trim() || null,
      initialDays: Number(initialDays) || 1
    });
  }

  return (
    <div className="mx-auto max-w-6xl px-4 py-10">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-3xl font-bold text-stone-900">Trip Planner</h1>
          <p className="mt-1 text-sm text-stone-600">
            Organize destinations, stays, restaurants, and traditional dishes into day-by-day itineraries.
          </p>
        </div>
        <Link
          to="/destinations"
          className="rounded-lg border border-stone-200 bg-white px-4 py-2 text-sm font-semibold text-stone-700 hover:border-brand-green hover:text-brand-green"
        >
          Browse Places
        </Link>
      </div>

      <section className="mt-8 rounded-xl border border-stone-200 bg-white p-6">
        <h2 className="text-lg font-bold text-stone-900">Create a New Trip</h2>
        <form onSubmit={handleCreate} className="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <div className="sm:col-span-2">
            <label htmlFor="trip-title" className="block text-xs font-semibold uppercase tracking-wide text-stone-600">
              Trip Title
            </label>
            <input
              id="trip-title"
              type="text"
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              placeholder="e.g. Northern Ethiopia Historic Circuit"
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
            />
          </div>

          <div>
            <label htmlFor="trip-start" className="block text-xs font-semibold uppercase tracking-wide text-stone-600">
              Start Date
            </label>
            <input
              id="trip-start"
              type="date"
              value={startDate}
              onChange={(e) => setStartDate(e.target.value)}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
            />
          </div>

          <div>
            <label htmlFor="trip-end" className="block text-xs font-semibold uppercase tracking-wide text-stone-600">
              End Date
            </label>
            <input
              id="trip-end"
              type="date"
              value={endDate}
              onChange={(e) => setEndDate(e.target.value)}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
            />
          </div>

          <div>
            <label htmlFor="trip-days" className="block text-xs font-semibold uppercase tracking-wide text-stone-600">
              Number of Days
            </label>
            <input
              id="trip-days"
              type="number"
              min="1"
              max="30"
              value={initialDays}
              onChange={(e) => setInitialDays(e.target.value)}
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
            />
          </div>

          <div className="sm:col-span-2 lg:col-span-3">
            <label htmlFor="trip-notes" className="block text-xs font-semibold uppercase tracking-wide text-stone-600">
              Notes
            </label>
            <input
              id="trip-notes"
              type="text"
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              placeholder="Optional reminders, flight notes, or travel preferences"
              className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
            />
          </div>

          {formError && (
            <p className="sm:col-span-2 lg:col-span-4 text-sm font-medium text-red-700">{formError}</p>
          )}

          <div className="sm:col-span-2 lg:col-span-4">
            <button
              type="submit"
              disabled={createMutation.isPending}
              className="rounded-lg bg-brand-green px-5 py-2.5 text-sm font-semibold text-white hover:opacity-90 disabled:opacity-60"
            >
              {createMutation.isPending ? 'Creating Trip...' : 'Create Trip'}
            </button>
          </div>
        </form>
      </section>

      <section className="mt-8">
        <h2 className="text-lg font-bold text-stone-900">My Trips</h2>

        {isLoading && (
          <div className="mt-4 grid gap-4 md:grid-cols-2 lg:grid-cols-3">
            {[1, 2, 3].map((n) => (
              <div key={n} className="h-40 animate-pulse rounded-xl bg-stone-200" />
            ))}
          </div>
        )}

        {isError && (
          <div className="mt-4 rounded-xl border border-red-200 bg-red-50 p-6 text-sm text-red-700">
            {error?.message || 'Unable to load trips.'}
          </div>
        )}

        {!isLoading && !isError && trips.length === 0 && (
          <div className="mt-4 rounded-xl border border-stone-200 bg-white p-10 text-center">
            <p className="text-base font-medium text-stone-800">No trips planned yet</p>
            <p className="mt-2 text-sm text-stone-600">
              Create your first trip above or add places directly from any destination, accommodation, restaurant, or food page.
            </p>
          </div>
        )}

        {!isLoading && !isError && trips.length > 0 && (
          <div className="mt-4 grid gap-5 md:grid-cols-2 lg:grid-cols-3">
            {trips.map((trip) => (
              <article
                key={trip.id}
                className="flex flex-col justify-between rounded-xl border border-stone-200 bg-white p-5 transition hover:border-brand-gold"
              >
                <div>
                  <div className="flex items-start justify-between gap-2">
                    <Link to={`/trips/${trip.id}`} className="text-lg font-bold text-stone-900 hover:text-brand-green">
                      {trip.title}
                    </Link>
                    {trip.isPublic && (
                      <span className="shrink-0 rounded-full bg-brand-cream px-2.5 py-0.5 text-xs font-semibold text-brand-earth">
                        Shared
                      </span>
                    )}
                  </div>

                  {(trip.startDate || trip.endDate) && (
                    <p className="mt-1 text-xs font-medium text-stone-500">
                      {trip.startDate || 'TBD'} to {trip.endDate || 'TBD'}
                    </p>
                  )}

                  {trip.notes && (
                    <p className="mt-2 line-clamp-2 text-sm text-stone-600">{trip.notes}</p>
                  )}
                </div>

                <div className="mt-5 flex items-center justify-between border-t border-stone-100 pt-3">
                  <span className="text-xs font-medium text-stone-600">
                    {trip.dayCount} {trip.dayCount === 1 ? 'day' : 'days'} · {trip.itemCount}{' '}
                    {trip.itemCount === 1 ? 'stop' : 'stops'}
                  </span>
                  <div className="flex items-center gap-3">
                    <Link
                      to={`/trips/${trip.id}`}
                      className="text-xs font-semibold text-brand-green hover:underline"
                    >
                      Open Planner
                    </Link>
                    <button
                      type="button"
                      onClick={() => deleteMutation.mutate(trip.id)}
                      disabled={deleteMutation.isPending}
                      className="text-xs font-medium text-red-700 hover:underline disabled:opacity-50"
                    >
                      Delete
                    </button>
                  </div>
                </div>
              </article>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
