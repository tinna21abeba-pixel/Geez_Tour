import { useState } from 'react';
import { Link } from 'react-router-dom';
import FavoriteButton from '../favorites/FavoriteButton';
import { resolveMediaUrl } from '../../services/apiClient';

export default function DestinationCard({ destination }) {
  const [imageError, setImageError] = useState(false);
  const cover = destination.images?.[0];
  const coverSrc = resolveMediaUrl(cover?.url);

  return (
    <Link
      to={`/destinations/${destination.slug}`}
      className="flex flex-col overflow-hidden rounded-xl border border-stone-200 bg-white transition hover:border-brand-gold"
    >
      <div className="relative h-44 w-full bg-brand-green">
        <div className="absolute right-3 top-3 z-10">
          <FavoriteButton targetType="Destination" targetId={destination.id} />
        </div>
        {coverSrc && !imageError ? (
          <img
            src={coverSrc}
            alt={cover.altText || destination.name}
            loading="lazy"
            onError={() => setImageError(true)}
            className="h-full w-full object-cover"
          />
        ) : (
          <div className="flex h-full w-full flex-col justify-end bg-brand-green p-4 text-white">
            <span className="text-xs font-semibold uppercase tracking-wider text-brand-gold">
              {destination.region}
            </span>
            <span className="text-lg font-bold">{destination.name}</span>
          </div>
        )}
      </div>

      <div className="flex flex-1 flex-col p-5">
        <div className="flex items-center justify-between gap-2 text-xs font-semibold uppercase tracking-wide">
          <span className="text-brand-earth">{destination.category}</span>
          <span className="text-stone-500">{destination.region}</span>
        </div>

        <h3 className="mt-2 text-lg font-bold text-stone-900">{destination.name}</h3>
        <p className="mt-1.5 flex-1 text-sm text-stone-600">{destination.summary}</p>

        <div className="mt-4 flex flex-wrap items-center justify-between gap-2 border-t border-stone-100 pt-3 text-xs text-stone-500">
          <span>Best: {destination.bestTimeToVisit}</span>
          <span className="font-semibold text-brand-green">
            Rating: {Number(destination.averageRating).toFixed(1)} ({destination.reviewCount})
          </span>
        </div>
      </div>
    </Link>
  );
}
