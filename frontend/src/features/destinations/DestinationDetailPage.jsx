import { useEffect, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Link, useParams } from 'react-router-dom';
import { MapContainer, TileLayer } from 'react-leaflet';
import { destinationsApi } from './destinationsApi';
import { foodsApi } from '../foods/foodsApi';
import { mapApi } from '../map/mapApi';
import MarkerClusterLayer from '../map/MarkerClusterLayer';
import FavoriteButton from '../favorites/FavoriteButton';
import AddToTripButton from '../trips/AddToTripButton';
import { resolveMediaUrl } from '../../services/apiClient';

const TILE_URL = import.meta.env.VITE_MAP_TILE_URL || 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png';

export default function DestinationDetailPage() {
  const { slug } = useParams();
  const [activeIndex, setActiveIndex] = useState(0);
  const [failedImages, setFailedImages] = useState({});

  useEffect(() => {
    setActiveIndex(0);
    setFailedImages({});
  }, [slug]);

  const { data: destination, isLoading, isError, error } = useQuery({
    queryKey: ['destination', slug],
    queryFn: () => destinationsApi.getBySlug(slug),
    retry: false
  });

  const { data: nearbyPlaces = [] } = useQuery({
    queryKey: ['destination-nearby', destination?.id],
    queryFn: () => mapApi.getNearbyByDestination(destination.id, { type: 'attraction', radiusKm: 200 }),
    enabled: Boolean(destination?.id)
  });

  const { data: nearbyAccommodations = [] } = useQuery({
    queryKey: ['destination-nearby-accommodations', destination?.id],
    queryFn: () => mapApi.getNearbyByDestination(destination.id, { type: 'accommodation', radiusKm: 25 }),
    enabled: Boolean(destination?.id)
  });

  const { data: nearbyRestaurants = [] } = useQuery({
    queryKey: ['destination-nearby-restaurants', destination?.id],
    queryFn: () => mapApi.getNearbyByDestination(destination.id, { type: 'restaurant', radiusKm: 25 }),
    enabled: Boolean(destination?.id)
  });

  const { data: destinationFoods } = useQuery({
    queryKey: ['destination-foods', destination?.slug],
    queryFn: () => foodsApi.getFoods({ destination: destination.slug, page: 1, pageSize: 6 }),
    enabled: Boolean(destination?.slug)
  });

  const linkedFoods = destinationFoods?.items || [];

  if (isLoading) {
    return (
      <div className="mx-auto max-w-5xl px-4 py-10">
        <p className="text-sm text-stone-600">Loading destination details...</p>
      </div>
    );
  }

  if (isError || !destination) {
    return (
      <div className="mx-auto max-w-3xl px-4 py-12">
        <div className="rounded-xl border border-stone-200 bg-white p-8">
          <h1 className="text-2xl font-bold text-stone-900">Destination Not Found</h1>
          <p className="mt-2 text-sm text-stone-600">
            {error?.message || 'The requested destination is unavailable.'}
          </p>
          <Link
            to="/destinations"
            className="mt-6 inline-block rounded-lg bg-brand-green px-4 py-2 text-sm font-medium text-white hover:opacity-90"
          >
            Back to Destinations
          </Link>
        </div>
      </div>
    );
  }

  const images = destination.images || [];
  const safeIndex = images.length > 0 ? Math.min(activeIndex, images.length - 1) : 0;
  const activeImage = images[safeIndex];
  const activeSrc = resolveMediaUrl(activeImage?.url);
  const directionsUrl = `https://www.google.com/maps/dir/?api=1&destination=${destination.latitude},${destination.longitude}`;

  const mapPlace = {
    id: destination.id,
    type: 'attraction',
    slug: destination.slug,
    name: destination.name,
    summary: destination.summary,
    category: destination.category,
    region: destination.region,
    city: destination.city,
    latitude: destination.latitude,
    longitude: destination.longitude,
    averageRating: destination.averageRating,
    reviewCount: destination.reviewCount,
    imageUrl: activeImage?.url || null,
    imageAlt: activeImage?.altText || destination.name,
    distanceKm: null
  };

  function showPrevious() {
    setActiveIndex((prev) => (prev - 1 + images.length) % images.length);
  }

  function showNext() {
    setActiveIndex((prev) => (prev + 1) % images.length);
  }

  return (
    <div className="mx-auto max-w-5xl px-4 py-10">
      <Link to="/destinations" className="text-sm font-medium text-brand-green hover:underline">
        Back to Destinations
      </Link>

      <article className="mt-4 overflow-hidden rounded-xl border border-stone-200 bg-white">
        <div className="relative h-72 w-full bg-brand-green sm:h-96">
          {activeSrc && !failedImages[safeIndex] ? (
            <img
              src={activeSrc}
              alt={activeImage.altText || destination.name}
              onError={() => setFailedImages((prev) => ({ ...prev, [safeIndex]: true }))}
              className="h-full w-full object-cover"
            />
          ) : (
            <div className="flex h-full w-full flex-col justify-end bg-brand-green p-8 text-white">
              <span className="text-xs font-semibold uppercase tracking-wider text-brand-gold">
                {destination.region}
              </span>
              <h2 className="mt-1 text-3xl font-bold">{destination.name}</h2>
            </div>
          )}

          {images.length > 1 && (
            <div className="absolute inset-x-0 bottom-3 flex items-center justify-between px-4">
              <button
                type="button"
                onClick={showPrevious}
                className="rounded-lg bg-stone-900/75 px-3 py-1.5 text-xs font-semibold text-white hover:bg-stone-900"
              >
                Previous
              </button>
              <span className="rounded-full bg-stone-900/75 px-3 py-1 text-xs font-medium text-white">
                {safeIndex + 1} / {images.length}
              </span>
              <button
                type="button"
                onClick={showNext}
                className="rounded-lg bg-stone-900/75 px-3 py-1.5 text-xs font-semibold text-white hover:bg-stone-900"
              >
                Next
              </button>
            </div>
          )}
        </div>

        {activeImage?.altText && (
          <div className="border-b border-stone-100 bg-stone-50 px-6 py-2 text-xs text-stone-600">
            {activeImage.altText}
          </div>
        )}

        {images.length > 1 && (
          <div className="flex gap-3 overflow-x-auto border-b border-stone-200 bg-stone-50 p-4">
            {images.map((image, index) => {
              const thumbSrc = resolveMediaUrl(image.url);
              const isSelected = index === safeIndex;

              return (
                <button
                  key={`${image.url}-${index}`}
                  type="button"
                  onClick={() => setActiveIndex(index)}
                  className={`h-16 w-24 shrink-0 overflow-hidden rounded-lg border-2 ${
                    isSelected ? 'border-brand-gold' : 'border-transparent opacity-75 hover:opacity-100'
                  }`}
                >
                  {thumbSrc && !failedImages[index] ? (
                    <img
                      src={thumbSrc}
                      alt={image.altText || destination.name}
                      onError={() => setFailedImages((prev) => ({ ...prev, [index]: true }))}
                      className="h-full w-full object-cover"
                    />
                  ) : (
                    <div className="flex h-full w-full items-center justify-center bg-brand-green text-xs text-white">
                      Photo {index + 1}
                    </div>
                  )}
                </button>
              );
            })}
          </div>
        )}

        <div className="p-6 sm:p-8">
          <div className="flex flex-wrap items-center justify-between gap-4">
            <div>
              <div className="flex flex-wrap items-center gap-3 text-xs font-semibold uppercase tracking-wide">
                <span className="rounded-md bg-brand-cream px-2.5 py-1 text-brand-earth">
                  {destination.category}
                </span>
                <span className="text-stone-500">
                  {destination.region}
                  {destination.city ? ` - ${destination.city}` : ''}
                </span>
              </div>
              <h1 className="mt-3 text-3xl font-bold text-stone-900">{destination.name}</h1>
            </div>

            <div className="flex flex-wrap items-start gap-3">
              <FavoriteButton targetType="Destination" targetId={destination.id} showLabel />
              <AddToTripButton targetType="Destination" targetId={destination.id} targetName={destination.name} />
              <div className="rounded-lg bg-stone-50 px-4 py-2 text-right">
                <p className="text-xs uppercase text-stone-500">Visitor Rating</p>
                <p className="text-lg font-bold text-brand-green">
                  {Number(destination.averageRating).toFixed(1)} / 5.0
                </p>
                <p className="text-xs text-stone-500">{destination.reviewCount} reviews</p>
              </div>
            </div>
          </div>

          <p className="mt-4 text-base font-medium text-stone-700">{destination.summary}</p>
          <p className="mt-4 whitespace-pre-line text-sm leading-relaxed text-stone-700">
            {destination.description}
          </p>

          <div className="mt-8 grid gap-4 rounded-xl bg-stone-50 p-5 sm:grid-cols-2 lg:grid-cols-3">
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Best Time to Visit</p>
              <p className="mt-1 text-sm font-semibold text-stone-900">
                {destination.bestTimeToVisit}
              </p>
            </div>
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Estimated Duration</p>
              <p className="mt-1 text-sm font-semibold text-stone-900">
                {destination.visitDurationHours ? `${destination.visitDurationHours} hours` : 'Flexible'}
              </p>
            </div>
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Elevation</p>
              <p className="mt-1 text-sm font-semibold text-stone-900">
                {destination.elevationM !== null && destination.elevationM !== undefined
                  ? `${destination.elevationM} m`
                  : 'Not specified'}
              </p>
            </div>
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Entry Fees</p>
              <p className="mt-1 text-sm text-stone-800">
                {destination.entryFeeInfo || 'Check locally at entrance'}
              </p>
            </div>
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Address</p>
              <p className="mt-1 text-sm text-stone-800">
                {destination.address || destination.city || destination.region}
              </p>
            </div>
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Location and Directions</p>
              <p className="mt-1 font-mono text-xs text-stone-700">
                {destination.latitude.toFixed(4)}, {destination.longitude.toFixed(4)}
              </p>
              <div className="mt-1 flex flex-wrap gap-3 text-xs font-semibold">
                <a
                  href={directionsUrl}
                  target="_blank"
                  rel="noreferrer"
                  className="text-brand-green hover:underline"
                >
                  Get Directions
                </a>
                <Link
                  to={`/map?destinationId=${destination.id}`}
                  className="text-brand-earth hover:underline"
                >
                  Open in Map Explorer
                </Link>
              </div>
            </div>
          </div>

          {destination.activities && destination.activities.length > 0 && (
            <div className="mt-8">
              <h2 className="text-lg font-semibold text-stone-900">Activities</h2>
              <div className="mt-3 flex flex-wrap gap-2">
                {destination.activities.map((activity) => (
                  <span
                    key={activity}
                    className="rounded-full border border-stone-200 bg-brand-cream px-3 py-1 text-xs font-medium text-stone-800"
                  >
                    {activity}
                  </span>
                ))}
              </div>
            </div>
          )}

          <div className="mt-8">
            <h2 className="text-lg font-semibold text-stone-900">Map Location</h2>
            <div className="mt-3 h-72 overflow-hidden rounded-xl border border-stone-200">
              <MapContainer
                key={destination.id}
                center={[destination.latitude, destination.longitude]}
                zoom={10}
                className="h-full w-full"
              >
                <TileLayer
                  attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
                  url={TILE_URL}
                />
                <MarkerClusterLayer places={[mapPlace]} />
              </MapContainer>
            </div>
          </div>

          {nearbyAccommodations.length > 0 && (
            <div className="mt-8">
              <div className="flex items-center justify-between gap-4">
                <h2 className="text-lg font-semibold text-stone-900">Nearby Accommodations</h2>
                <Link
                  to={`/accommodations?destination=${destination.slug}`}
                  className="text-xs font-semibold text-brand-green hover:underline"
                >
                  View all nearby stays
                </Link>
              </div>
              <div className="mt-3 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                {nearbyAccommodations.map((place) => (
                  <Link
                    key={place.id}
                    to={`/accommodations/${place.slug}`}
                    className="rounded-lg border border-stone-200 p-4 hover:border-brand-gold"
                  >
                    <div className="flex items-center justify-between gap-2 text-xs">
                      <span className="font-semibold uppercase text-brand-earth">{place.category}</span>
                      <span className="font-semibold text-brand-green">{place.distanceKm} km away</span>
                    </div>
                    <p className="mt-1 font-bold text-stone-900">{place.name}</p>
                    {place.priceMin !== null && place.priceMin !== undefined && (
                      <p className="mt-1 text-xs font-medium text-stone-700">
                        {place.priceMin} - {place.priceMax} {place.currency} / night
                      </p>
                    )}
                  </Link>
                ))}
              </div>
            </div>
          )}

          {nearbyRestaurants.length > 0 && (
            <div className="mt-8">
              <div className="flex items-center justify-between gap-4">
                <h2 className="text-lg font-semibold text-stone-900">Nearby Restaurants</h2>
                <Link
                  to={`/restaurants?destination=${destination.slug}`}
                  className="text-xs font-semibold text-brand-green hover:underline"
                >
                  View all restaurants
                </Link>
              </div>
              <div className="mt-3 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                {nearbyRestaurants.map((place) => (
                  <Link
                    key={place.id}
                    to={`/restaurants/${place.slug}`}
                    className="rounded-lg border border-stone-200 p-4 hover:border-brand-gold"
                  >
                    <div className="flex items-center justify-between gap-2 text-xs">
                      <span className="font-semibold uppercase text-brand-earth">{place.category}</span>
                      <span className="font-semibold text-brand-green">{place.distanceKm} km away</span>
                    </div>
                    <p className="mt-1 font-bold text-stone-900">{place.name}</p>
                    {place.priceLevel && (
                      <p className="mt-1 text-xs font-medium text-stone-600">
                        Price: {'$'.repeat(place.priceLevel)}
                      </p>
                    )}
                  </Link>
                ))}
              </div>
            </div>
          )}

          {linkedFoods.length > 0 && (
            <div className="mt-8">
              <div className="flex items-center justify-between gap-4">
                <h2 className="text-lg font-semibold text-stone-900">Traditional Foods to Try</h2>
                <Link
                  to={`/foods?destination=${destination.slug}`}
                  className="text-xs font-semibold text-brand-green hover:underline"
                >
                  Explore all foods
                </Link>
              </div>
              <div className="mt-3 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                {linkedFoods.map((food) => (
                  <Link
                    key={food.id}
                    to={`/foods/${food.slug}`}
                    className="rounded-lg border border-stone-200 p-4 hover:border-brand-gold"
                  >
                    <p className="font-bold text-stone-900">{food.name}</p>
                    <p className="mt-1 line-clamp-2 text-xs text-stone-600">{food.description}</p>
                  </Link>
                ))}
              </div>
            </div>
          )}

          {nearbyPlaces.length > 0 && (
            <div className="mt-8">
              <h2 className="text-lg font-semibold text-stone-900">Nearby Destinations</h2>
              <div className="mt-3 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                {nearbyPlaces.map((place) => (
                  <Link
                    key={place.id}
                    to={`/destinations/${place.slug}`}
                    className="rounded-lg border border-stone-200 p-4 hover:border-brand-gold"
                  >
                    <div className="flex items-center justify-between gap-2 text-xs">
                      <span className="font-semibold uppercase text-brand-earth">{place.category}</span>
                      <span className="font-semibold text-brand-green">{place.distanceKm} km away</span>
                    </div>
                    <p className="mt-1 font-bold text-stone-900">{place.name}</p>
                    <p className="mt-1 text-xs text-stone-600">{place.region}</p>
                  </Link>
                ))}
              </div>
            </div>
          )}
        </div>
      </article>
    </div>
  );
}
