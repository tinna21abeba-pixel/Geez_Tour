import { useQuery } from '@tanstack/react-query';
import { Link, useParams } from 'react-router-dom';
import { tripsApi } from './tripsApi';
import TripItineraryMap, { getTripTargetPath } from './TripItineraryMap';
import { resolveMediaUrl } from '../../services/apiClient';

export default function SharedTripPage() {
  const { token } = useParams();

  const { data: trip, isLoading, isError, error } = useQuery({
    queryKey: ['shared-trip', token],
    queryFn: () => tripsApi.getSharedTrip(token)
  });

  if (isLoading) {
    return (
      <div className="mx-auto max-w-5xl px-4 py-10">
        <div className="h-48 animate-pulse rounded-xl bg-stone-200" />
      </div>
    );
  }

  if (isError || !trip) {
    return (
      <div className="mx-auto max-w-3xl px-4 py-12">
        <div className="rounded-xl border border-stone-200 bg-white p-8">
          <h1 className="text-2xl font-bold text-stone-900">Shared Itinerary Unavailable</h1>
          <p className="mt-2 text-sm text-stone-600">
            {error?.message || 'This shared trip link is invalid or sharing has been turned off.'}
          </p>
          <Link
            to="/destinations"
            className="mt-6 inline-block rounded-lg bg-brand-green px-4 py-2 text-sm font-medium text-white"
          >
            Explore Destinations
          </Link>
        </div>
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-5xl px-4 py-10">
      <section className="rounded-xl border border-stone-200 bg-white p-6">
        <span className="inline-block rounded-full bg-brand-cream px-3 py-1 text-xs font-semibold text-brand-earth">
          Shared Itinerary by {trip.ownerName}
        </span>
        <h1 className="mt-3 text-3xl font-bold text-stone-900">{trip.title}</h1>
        {(trip.startDate || trip.endDate) && (
          <p className="mt-1 text-sm font-medium text-stone-500">
            {trip.startDate || 'Flexible'} to {trip.endDate || 'Flexible'}
          </p>
        )}
        {trip.notes && <p className="mt-3 text-sm text-stone-700">{trip.notes}</p>}
      </section>

      <div className="mt-6">
        <TripItineraryMap days={trip.days || []} />
      </div>

      <div className="mt-6 space-y-5">
        {(trip.days || []).map((day) => (
          <section key={day.id} className="rounded-xl border border-stone-200 bg-white p-5">
            <div className="border-b border-stone-100 pb-3">
              <span className="text-xs font-bold uppercase tracking-wide text-brand-earth">
                Day {day.dayNumber}
              </span>
              <h2 className="text-base font-bold text-stone-900">
                {day.title || `Day ${day.dayNumber}`}
              </h2>
            </div>

            {(!day.items || day.items.length === 0) ? (
              <p className="mt-4 text-xs text-stone-500">No items scheduled for this day.</p>
            ) : (
              <div className="mt-4 space-y-3">
                {day.items.map((item, index) => {
                  const imageSrc = resolveMediaUrl(item.imageUrl);
                  return (
                    <div
                      key={item.id}
                      className="flex items-start gap-3 rounded-lg border border-stone-200 bg-stone-50 p-3.5"
                    >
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
                          className="mt-1 block text-sm font-bold text-stone-900 hover:text-brand-green"
                        >
                          {item.title}
                        </Link>
                        {item.subtitle && <p className="text-xs text-stone-500">{item.subtitle}</p>}
                        {item.notes && <p className="mt-1 text-xs text-stone-700">{item.notes}</p>}
                      </div>
                    </div>
                  );
                })}
              </div>
            )}
          </section>
        ))}
      </div>
    </div>
  );
}
