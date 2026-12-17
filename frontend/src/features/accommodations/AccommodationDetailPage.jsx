import { useEffect, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Link, useParams } from 'react-router-dom';
import { MapContainer, TileLayer } from 'react-leaflet';
import { accommodationsApi } from './accommodationsApi';
import { mapApi } from '../map/mapApi';
import MarkerClusterLayer from '../map/MarkerClusterLayer';
import FavoriteButton from '../favorites/FavoriteButton';
import AddToTripButton from '../trips/AddToTripButton';
import { resolveMediaUrl } from '../../services/apiClient';

const TILE_URL = import.meta.env.VITE_MAP_TILE_URL || 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png';

export default function AccommodationDetailPage() {
  const { slug } = useParams();
  const [activeIndex, setActiveIndex] = useState(0);
  const [failedImages, setFailedImages] = useState({});

  useEffect(() => {
    setActiveIndex(0);
    setFailedImages({});
  }, [slug]);

  const { data: accommodation, isLoading, isError, error } = useQuery({
    queryKey: ['accommodation', slug],
    queryFn: () => accommodationsApi.getBySlug(slug),
    retry: false
  });

  const { data: nearbyAttractions = [] } = useQuery({
    queryKey: ['accommodation-nearby-attractions', accommodation?.id],
    queryFn: () =>
      mapApi.getNearbyByCoordinates({
        lat: accommodation.latitude,
        lng: accommodation.longitude,
        type: 'attraction',
        radiusKm: 50
      }),
    enabled: Boolean(accommodation?.id)
  });

  if (isLoading) {
    return (
      <div className="mx-auto max-w-5xl px-4 py-10">
        <p className="text-sm text-stone-600">Loading accommodation details...</p>
      </div>
    );
  }

  if (isError || !accommodation) {
    return (
      <div className="mx-auto max-w-3xl px-4 py-12">
        <div className="rounded-xl border border-stone-200 bg-white p-8">
          <h1 className="text-2xl font-bold text-stone-900">Accommodation Not Found</h1>
          <p className="mt-2 text-sm text-stone-600">
            {error?.message || 'The requested accommodation is unavailable.'}
          </p>
          <Link
            to="/accommodations"
            className="mt-6 inline-block rounded-lg bg-brand-green px-4 py-2 text-sm font-medium text-white hover:opacity-90"
          >
            Back to Accommodations
          </Link>
        </div>
      </div>
    );
  }

  const images = accommodation.images || [];
  const safeIndex = images.length > 0 ? Math.min(activeIndex, images.length - 1) : 0;
  const activeImage = images[safeIndex];
  const activeSrc = resolveMediaUrl(activeImage?.url);
  const directionsUrl = `https://www.google.com/maps/dir/?api=1&destination=${accommodation.latitude},${accommodation.longitude}`;

  const mapPlace = {
    id: accommodation.id,
    type: 'accommodation',
    slug: accommodation.slug,
    name: accommodation.name,
    summary: accommodation.description,
    category: accommodation.type,
    region: accommodation.destinationName,
    city: accommodation.destinationName,
    latitude: accommodation.latitude,
    longitude: accommodation.longitude,
    averageRating: accommodation.averageRating,
    reviewCount: accommodation.reviewCount,
    imageUrl: activeImage?.url || null,
    imageAlt: activeImage?.altText || accommodation.name,
    distanceKm: null,
    priceMin: accommodation.priceMin,
    priceMax: accommodation.priceMax,
    currency: accommodation.currency
  };

  return (
    <div className="mx-auto max-w-5xl px-4 py-10">
      <Link to="/accommodations" className="text-sm font-medium text-brand-green hover:underline">
        Back to Accommodations
      </Link>

      <article className="mt-4 overflow-hidden rounded-xl border border-stone-200 bg-white">
        <div className="relative h-72 w-full bg-brand-green sm:h-96">
          {activeSrc && !failedImages[safeIndex] ? (
            <img
              src={activeSrc}
              alt={activeImage.altText || accommodation.name}
              onError={() => setFailedImages((prev) => ({ ...prev, [safeIndex]: true }))}
              className="h-full w-full object-cover"
            />
          ) : (
            <div className="flex h-full w-full flex-col justify-end bg-brand-green p-8 text-white">
              <span className="text-xs font-semibold uppercase tracking-wider text-brand-gold">
                {accommodation.type}
              </span>
              <h2 className="mt-1 text-3xl font-bold">{accommodation.name}</h2>
            </div>
          )}

          {images.length > 1 && (
            <div className="absolute inset-x-0 bottom-3 flex items-center justify-between px-4">
              <button
                type="button"
                onClick={() => setActiveIndex((prev) => (prev - 1 + images.length) % images.length)}
                className="rounded-lg bg-stone-900/75 px-3 py-1.5 text-xs font-semibold text-white hover:bg-stone-900"
              >
                Previous
              </button>
              <span className="rounded-full bg-stone-900/75 px-3 py-1 text-xs font-medium text-white">
                {safeIndex + 1} / {images.length}
              </span>
              <button
                type="button"
                onClick={() => setActiveIndex((prev) => (prev + 1) % images.length)}
                className="rounded-lg bg-stone-900/75 px-3 py-1.5 text-xs font-semibold text-white hover:bg-stone-900"
              >
                Next
              </button>
            </div>
          )}
        </div>

        <div className="p-6 sm:p-8">
          <div className="flex flex-wrap items-start justify-between gap-4">
            <div>
              <div className="flex flex-wrap items-center gap-3 text-xs font-semibold uppercase tracking-wide">
                <span className="rounded-md bg-brand-cream px-2.5 py-1 text-brand-earth">
                  {accommodation.type}
                </span>
                <Link
                  to={`/destinations/${accommodation.destinationSlug}`}
                  className="text-brand-green hover:underline"
                >
                  Near {accommodation.destinationName}
                </Link>
                {accommodation.starRating && (
                  <span className="text-stone-500">{accommodation.starRating}-Star Class</span>
                )}
              </div>
              <h1 className="mt-3 text-3xl font-bold text-stone-900">{accommodation.name}</h1>
            </div>

            <div className="flex flex-wrap items-start gap-3">
              <FavoriteButton targetType="Accommodation" targetId={accommodation.id} showLabel />
              <AddToTripButton targetType="Accommodation" targetId={accommodation.id} targetName={accommodation.name} />
              <div className="rounded-lg bg-stone-50 px-4 py-2 text-right">
                <p className="text-xs uppercase text-stone-500">Per Night</p>
                <p className="text-lg font-bold text-brand-green">
                  {accommodation.priceMin} - {accommodation.priceMax} {accommodation.currency}
                </p>
                <p className="text-xs text-stone-600">
                  Rating: {Number(accommodation.averageRating).toFixed(1)} ({accommodation.reviewCount} reviews)
                </p>
              </div>
            </div>
          </div>

          <p className="mt-4 whitespace-pre-line text-sm leading-relaxed text-stone-700">
            {accommodation.description}
          </p>

          <div className="mt-8 grid gap-4 rounded-xl bg-stone-50 p-5 sm:grid-cols-2 lg:grid-cols-3">
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Address</p>
              <p className="mt-1 text-sm text-stone-800">
                {accommodation.address || accommodation.destinationName}
              </p>
            </div>
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Phone</p>
              <p className="mt-1 text-sm text-stone-800">
                {accommodation.phone || 'Not listed'}
              </p>
            </div>
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Email</p>
              <p className="mt-1 text-sm text-stone-800">
                {accommodation.email || 'Not listed'}
              </p>
            </div>
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Website</p>
              {accommodation.website ? (
                <a
                  href={accommodation.website}
                  target="_blank"
                  rel="noreferrer"
                  className="mt-1 inline-block text-sm font-semibold text-brand-green hover:underline"
                >
                  Visit Website
                </a>
              ) : (
                <p className="mt-1 text-sm text-stone-800">Not listed</p>
              )}
            </div>
            <div className="sm:col-span-2">
              <p className="text-xs font-medium uppercase text-stone-500">Coordinates and Directions</p>
              <p className="mt-1 font-mono text-xs text-stone-700">
                {accommodation.latitude.toFixed(4)}, {accommodation.longitude.toFixed(4)}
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
                  to={`/map?destinationId=${accommodation.destinationId}`}
                  className="text-brand-earth hover:underline"
                >
                  Open in Map Explorer
                </Link>
              </div>
            </div>
          </div>

          {accommodation.facilities && accommodation.facilities.length > 0 && (
            <div className="mt-8">
              <h2 className="text-lg font-semibold text-stone-900">Facilities</h2>
              <div className="mt-3 flex flex-wrap gap-2">
                {accommodation.facilities.map((facility) => (
                  <span
                    key={facility.id}
                    className="rounded-full border border-stone-200 bg-brand-cream px-3 py-1 text-xs font-medium text-stone-800"
                  >
                    {facility.name}
                  </span>
                ))}
              </div>
            </div>
          )}

          <div className="mt-8">
            <h2 className="text-lg font-semibold text-stone-900">Location</h2>
            <div className="mt-3 h-72 overflow-hidden rounded-xl border border-stone-200">
              <MapContainer
                key={accommodation.id}
                center={[accommodation.latitude, accommodation.longitude]}
                zoom={12}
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

          {nearbyAttractions.length > 0 && (
            <div className="mt-8">
              <h2 className="text-lg font-semibold text-stone-900">Nearby Attractions</h2>
              <div className="mt-3 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                {nearbyAttractions.map((place) => (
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
