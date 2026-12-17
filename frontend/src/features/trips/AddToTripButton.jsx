import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';
import { tripsApi } from './tripsApi';

export default function AddToTripButton({ targetType, targetId, targetName = '' }) {
  const { isAuthenticated } = useAuth();
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  const [open, setOpen] = useState(false);
  const [selectedTripId, setSelectedTripId] = useState('');
  const [selectedDayId, setSelectedDayId] = useState('');
  const [startTime, setStartTime] = useState('');
  const [notes, setNotes] = useState('');
  const [showQuickCreate, setShowQuickCreate] = useState(false);
  const [newTripTitle, setNewTripTitle] = useState('');
  const [newTripDays, setNewTripDays] = useState('3');
  const [errorMessage, setErrorMessage] = useState('');
  const [addedTripId, setAddedTripId] = useState('');

  const { data: trips = [], isLoading: loadingTrips } = useQuery({
    queryKey: ['trips'],
    queryFn: () => tripsApi.getMyTrips(),
    enabled: open && isAuthenticated
  });

  useEffect(() => {
    if (!open) {
      return;
    }
    if (trips.length > 0 && !selectedTripId) {
      setSelectedTripId(trips[0].id);
    }
    if (trips.length === 0 && !loadingTrips) {
      setShowQuickCreate(true);
    }
  }, [open, trips, selectedTripId, loadingTrips]);

  const { data: selectedTrip, isLoading: loadingTripDetail } = useQuery({
    queryKey: ['trip', selectedTripId],
    queryFn: () => tripsApi.getTripById(selectedTripId),
    enabled: open && Boolean(selectedTripId)
  });

  useEffect(() => {
    const days = selectedTrip?.days || [];
    if (days.length > 0 && !days.some((d) => d.id === selectedDayId)) {
      setSelectedDayId(days[0].id);
    }
  }, [selectedTrip, selectedDayId]);

  const createTripMutation = useMutation({
    mutationFn: (payload) => tripsApi.createTrip(payload),
    onSuccess: (created) => {
      queryClient.invalidateQueries({ queryKey: ['trips'] });
      queryClient.setQueryData(['trip', created.id], created);
      setSelectedTripId(created.id);
      if (created.days?.length > 0) {
        setSelectedDayId(created.days[0].id);
      }
      setNewTripTitle('');
      setShowQuickCreate(false);
      setErrorMessage('');
    },
    onError: (err) => {
      setErrorMessage(err.message || 'Could not create trip.');
    }
  });

  const addItemMutation = useMutation({
    mutationFn: () =>
      tripsApi.addItem(selectedTripId, selectedDayId, {
        targetType,
        targetId,
        startTime: startTime.trim() || null,
        notes: notes.trim() || null
      }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['trips'] });
      queryClient.invalidateQueries({ queryKey: ['trip', selectedTripId] });
      setAddedTripId(selectedTripId);
      setStartTime('');
      setNotes('');
      setErrorMessage('');
    },
    onError: (err) => {
      setErrorMessage(err.message || 'Could not add item to trip.');
    }
  });

  function handleOpen() {
    if (!isAuthenticated) {
      navigate('/login');
      return;
    }
    setAddedTripId('');
    setErrorMessage('');
    setOpen(true);
  }

  function handleCreateTrip(event) {
    event.preventDefault();
    setErrorMessage('');
    if (!newTripTitle.trim()) {
      setErrorMessage('Enter a trip title.');
      return;
    }
    createTripMutation.mutate({
      title: newTripTitle.trim(),
      initialDays: Number(newTripDays) || 3
    });
  }

  function handleAddSubmit(event) {
    event.preventDefault();
    setErrorMessage('');
    if (!selectedTripId || !selectedDayId) {
      setErrorMessage('Choose a trip and a day first.');
      return;
    }
    addItemMutation.mutate();
  }

  return (
    <>
      <button
        type="button"
        onClick={handleOpen}
        className="inline-flex items-center gap-1.5 rounded-full border border-brand-green bg-white px-3 py-1.5 text-xs font-semibold text-brand-green shadow-sm transition hover:bg-brand-green hover:text-white"
      >
        Add to Trip
      </button>

      {open && (
        <div
          className="fixed inset-0 z-[1000] flex items-center justify-center bg-stone-900/50 px-4"
          onClick={() => setOpen(false)}
        >
          <div
            className="w-full max-w-md rounded-xl border border-stone-200 bg-white p-6 shadow-xl"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="flex items-start justify-between gap-3">
              <div>
                <h2 className="text-lg font-bold text-stone-900">Add to Trip</h2>
                {targetName && (
                  <p className="mt-0.5 text-xs text-stone-600">{targetName}</p>
                )}
              </div>
              <button
                type="button"
                onClick={() => setOpen(false)}
                className="rounded px-2 py-1 text-xs font-semibold text-stone-500 hover:bg-stone-100"
              >
                Close
              </button>
            </div>

            {addedTripId ? (
              <div className="mt-5 rounded-lg border border-emerald-200 bg-emerald-50 p-4 text-sm text-emerald-900">
                <p className="font-semibold">Added to your itinerary.</p>
                <div className="mt-3 flex flex-wrap gap-3">
                  <Link
                    to={`/trips/${addedTripId}`}
                    onClick={() => setOpen(false)}
                    className="rounded-lg bg-brand-green px-3.5 py-1.5 text-xs font-semibold text-white"
                  >
                    Open Trip Planner
                  </Link>
                  <button
                    type="button"
                    onClick={() => setAddedTripId('')}
                    className="rounded-lg border border-stone-300 bg-white px-3.5 py-1.5 text-xs font-semibold text-stone-700"
                  >
                    Add Another Day
                  </button>
                </div>
              </div>
            ) : (
              <div className="mt-4 space-y-4">
                {trips.length > 0 && (
                  <div className="flex items-center justify-between">
                    <span className="text-xs font-semibold uppercase text-stone-600">
                      {showQuickCreate ? 'Create New Trip' : 'Choose Existing Trip'}
                    </span>
                    <button
                      type="button"
                      onClick={() => {
                        setShowQuickCreate((prev) => !prev);
                        setErrorMessage('');
                      }}
                      className="text-xs font-semibold text-brand-green hover:underline"
                    >
                      {showQuickCreate ? 'Select Existing Trip' : 'Create New Trip'}
                    </button>
                  </div>
                )}

                {showQuickCreate ? (
                  <form onSubmit={handleCreateTrip} className="space-y-3 rounded-lg bg-stone-50 p-4">
                    <div>
                      <label className="block text-xs font-semibold uppercase text-stone-600">
                        New Trip Title
                      </label>
                      <input
                        type="text"
                        value={newTripTitle}
                        onChange={(e) => setNewTripTitle(e.target.value)}
                        placeholder="e.g. Lalibela & Gondar Escape"
                        className="mt-1 w-full rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
                      />
                    </div>
                    <div>
                      <label className="block text-xs font-semibold uppercase text-stone-600">
                        Days
                      </label>
                      <input
                        type="number"
                        min="1"
                        max="30"
                        value={newTripDays}
                        onChange={(e) => setNewTripDays(e.target.value)}
                        className="mt-1 w-full rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
                      />
                    </div>
                    <button
                      type="submit"
                      disabled={createTripMutation.isPending}
                      className="w-full rounded-lg bg-brand-green px-4 py-2 text-xs font-semibold text-white hover:opacity-90 disabled:opacity-60"
                    >
                      {createTripMutation.isPending ? 'Creating Trip...' : 'Create Trip & Continue'}
                    </button>
                  </form>
                ) : (
                  <form onSubmit={handleAddSubmit} className="space-y-3">
                    <div>
                      <label className="block text-xs font-semibold uppercase text-stone-600">
                        Trip
                      </label>
                      <select
                        value={selectedTripId}
                        onChange={(e) => {
                          setSelectedTripId(e.target.value);
                          setSelectedDayId('');
                        }}
                        disabled={loadingTrips}
                        className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
                      >
                        {trips.map((t) => (
                          <option key={t.id} value={t.id}>
                            {t.title} ({t.dayCount} {t.dayCount === 1 ? 'day' : 'days'})
                          </option>
                        ))}
                      </select>
                    </div>

                    <div>
                      <label className="block text-xs font-semibold uppercase text-stone-600">
                        Day
                      </label>
                      <select
                        value={selectedDayId}
                        onChange={(e) => setSelectedDayId(e.target.value)}
                        disabled={loadingTripDetail || !(selectedTrip?.days?.length)}
                        className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
                      >
                        {(selectedTrip?.days || []).map((day) => (
                          <option key={day.id} value={day.id}>
                            Day {day.dayNumber}{day.title && day.title !== `Day ${day.dayNumber}` ? ` - ${day.title}` : ''}
                          </option>
                        ))}
                      </select>
                    </div>

                    <div className="grid gap-3 sm:grid-cols-2">
                      <div>
                        <label className="block text-xs font-semibold uppercase text-stone-600">
                          Start Time (Optional)
                        </label>
                        <input
                          type="time"
                          value={startTime}
                          onChange={(e) => setStartTime(e.target.value)}
                          className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
                        />
                      </div>
                      <div>
                        <label className="block text-xs font-semibold uppercase text-stone-600">
                          Notes (Optional)
                        </label>
                        <input
                          type="text"
                          value={notes}
                          onChange={(e) => setNotes(e.target.value)}
                          placeholder="Morning visit..."
                          className="mt-1 w-full rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
                        />
                      </div>
                    </div>

                    <button
                      type="submit"
                      disabled={addItemMutation.isPending || !selectedDayId}
                      className="w-full rounded-lg bg-brand-green px-4 py-2.5 text-sm font-semibold text-white hover:opacity-90 disabled:opacity-60"
                    >
                      {addItemMutation.isPending ? 'Adding...' : 'Add to Itinerary'}
                    </button>
                  </form>
                )}

                {errorMessage && (
                  <p className="text-xs font-medium text-red-700">{errorMessage}</p>
                )}
              </div>
            )}
          </div>
        </div>
      )}
    </>
  );
}
