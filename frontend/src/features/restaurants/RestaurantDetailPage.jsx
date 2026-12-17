import { useEffect, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Link, useParams } from 'react-router-dom';
import { MapContainer, TileLayer } from 'react-leaflet';
import { restaurantsApi } from './restaurantsApi';
import MarkerClusterLayer from '../map/MarkerClusterLayer';
import FavoriteButton from '../favorites/FavoriteButton';
import AddToTripButton from '../trips/AddToTripButton';
import { resolveMediaUrl } from '../../services/apiClient';

const TILE_URL = import.meta.env.VITE_MAP_TILE_URL || 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png';

export default function RestaurantDetailPage() {
  const { slug } = useParams();
  const [imageError, setImageError] = useState(false);

  useEffect(() => {
    setImageError(false);
  }, [slug]);

  const { data: restaurant, isLoading, isError, error } = useQuery({
    queryKey: ['restaurant', slug],
    queryFn: () => restaurantsApi.getBySlug(slug),
    retry: false
  });

  if (isLoading) {
    return (
      <div className="mx-auto max-w-5xl px-4 py-10">
        <p className="text-sm text-stone-600">Loading restaurant details...</p>
      </div>
    );
  }

  if (isError || !restaurant) {
    return (
      <div className="mx-auto max-w-3xl px-4 py-12">
        <div className="rounded-xl border border-stone-200 bg-white p-8">
          <h1 className="text-2xl font-bold text-stone-900">Restaurant Not Found</h1>
          <p className="mt-2 text-sm text-stone-600">{error?.message || 'Unable to load restaurant details.'}</p>
          <Link
            to="/restaurants"
            className="mt-6 inline-block rounded-lg bg-brand-green px-4 py-2 text-sm font-medium text-white"
          >
            Back to Restaurants
          </Link>
        </div>
      </div>
    );
  }

  const cover = restaurant.images?.[0];
  const coverSrc = resolveMediaUrl(cover?.url);
  const directionsUrl = `https://www.google.com/maps/dir/?api=1&destination=${restaurant.latitude},${restaurant.longitude}`;
  const openingEntries = Object.entries(restaurant.openingHours || {});

  const mapPlace = {
    id: restaurant.id,
    type: 'restaurant',
    slug: restaurant.slug,
    name: restaurant.name,
    summary: restaurant.description,
    category: restaurant.cuisines?.[0]?.name || 'Restaurant',
    region: restaurant.destinationName,
    city: restaurant.destinationName,
    latitude: restaurant.latitude,
    longitude: restaurant.longitude,
    averageRating: restaurant.averageRating,
    reviewCount: restaurant.reviewCount,
    imageUrl: cover?.url || null,
    imageAlt: cover?.altText || restaurant.name,
    distanceKm: null,
    priceLevel: restaurant.priceLevel
  };

  return (
    <div className="mx-auto max-w-5xl px-4 py-10">
      <Link to="/restaurants" className="text-sm font-medium text-brand-green hover:underline">
        Back to Restaurants
      </Link>

      <article className="mt-4 overflow-hidden rounded-xl border border-stone-200 bg-white">
        <div className="h-72 w-full bg-brand-green sm:h-96">
          {coverSrc && !imageError ? (
            <img
              src={coverSrc}
              alt={cover.altText || restaurant.name}
              onError={() => setImageError(true)}
              className="h-full w-full object-cover"
            />
          ) : (
            <div className="flex h-full w-full flex-col justify-end bg-brand-green p-8 text-white">
              <span className="text-xs font-semibold uppercase tracking-wider text-brand-gold">
                {restaurant.destinationName}
              </span>
              <h2 className="mt-1 text-3xl font-bold">{restaurant.name}</h2>
            </div>
          )}
        </div>

        <div className="p-6 sm:p-8">
          <div className="flex flex-wrap items-start justify-between gap-4">
            <div>
              <div className="flex flex-wrap items-center gap-3 text-xs font-semibold uppercase tracking-wide">
                <span className="rounded-md bg-brand-cream px-2.5 py-1 text-brand-earth">
                  {'$'.repeat(restaurant.priceLevel || 2)}
                </span>
                <Link
                  to={`/destinations/${restaurant.destinationSlug}`}
                  className="text-brand-green hover:underline"
                >
                  Near {restaurant.destinationName}
                </Link>
              </div>
              <h1 className="mt-3 text-3xl font-bold text-stone-900">{restaurant.name}</h1>
            </div>

            <div className="flex flex-wrap items-start gap-3">
              <FavoriteButton targetType="Restaurant" targetId={restaurant.id} showLabel />
              <AddToTripButton targetType="Restaurant" targetId={restaurant.id} targetName={restaurant.name} />
              <div className="rounded-lg bg-stone-50 px-4 py-2 text-right">
                <p className="text-xs uppercase text-stone-500">Visitor Rating</p>
                <p className="text-lg font-bold text-brand-green">
                  {Number(restaurant.averageRating).toFixed(1)} / 5.0
                </p>
                <p className="text-xs text-stone-500">{restaurant.reviewCount} reviews</p>
              </div>
            </div>
          </div>

          <p className="mt-4 whitespace-pre-line text-sm leading-relaxed text-stone-700">
            {restaurant.description}
          </p>

          <div className="mt-8 grid gap-4 rounded-xl bg-stone-50 p-5 sm:grid-cols-2 lg:grid-cols-3">
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Address</p>
              <p className="mt-1 text-sm text-stone-800">
                {restaurant.address || restaurant.destinationName}
              </p>
            </div>
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Phone</p>
              <p className="mt-1 text-sm text-stone-800">{restaurant.phone || 'Not listed'}</p>
            </div>
            <div>
              <p className="text-xs font-medium uppercase text-stone-500">Opening Hours</p>
              {openingEntries.length > 0 ? (
                openingEntries.map(([key, hours]) => (
                  <p key={key} className="mt-1 text-sm text-stone-800">
                    {hours}
                  </p>
                ))
              ) : (
                <p className="mt-1 text-sm text-stone-800">Daily</p>
              )}
            </div>
            <div className="sm:col-span-3">
              <p className="text-xs font-medium uppercase text-stone-500">Location and Directions</p>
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
                  to={`/map?destinationId=${restaurant.destinationId}`}
                  className="text-brand-earth hover:underline"
                >
                  Open in Map Explorer
                </Link>
              </div>
            </div>
          </div>

          {restaurant.cuisines && restaurant.cuisines.length > 0 && (
            <div className="mt-8">
              <h2 className="text-lg font-semibold text-stone-900">Cuisines</h2>
              <div className="mt-3 flex flex-wrap gap-2">
                {restaurant.cuisines.map((cuisine) => (
                  <span
                    key={cuisine.id}
                    className="rounded-full border border-stone-200 bg-brand-cream px-3 py-1 text-xs font-medium text-stone-800"
                  >
                    {cuisine.name}
                  </span>
                ))}
              </div>
            </div>
          )}

          {restaurant.foods && restaurant.foods.length > 0 && (
            <div className="mt-8">
              <h2 className="text-lg font-semibold text-stone-900">Traditional Foods Served Here</h2>
              <div className="mt-3 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
                {restaurant.foods.map((food) => (
                  <Link
                    key={food.id}
                    to={`/foods/${food.slug}`}
                    className="rounded-lg border border-stone-200 p-4 hover:border-brand-gold"
                  >
                    <p className="font-bold text-stone-900">{food.name}</p>
                    <p className="mt-1 text-xs text-stone-600">
                      {food.isFastingFriendly ? 'Fasting-friendly' : food.isVegetarian ? 'Vegetarian' : 'Traditional dish'}
                    </p>
                  </Link>
                ))}
              </div>
            </div>
          )}

          <div className="mt-8">
            <h2 className="text-lg font-semibold text-stone-900">Map Location</h2>
            <div className="mt-3 h-72 overflow-hidden rounded-xl border border-stone-200">
              <MapContainer
                key={restaurant.id}
                center={[restaurant.latitude, restaurant.longitude]}
                zoom={13}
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
        </div>
      </article>
    </div>
  );
}
