import { useCallback, useEffect, useMemo, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Link, useSearchParams } from 'react-router-dom';
import { Circle, MapContainer, Marker, Popup, TileLayer, useMap, useMapEvents } from 'react-leaflet';
import MarkerClusterLayer from './MarkerClusterLayer';
import { mapApi } from './mapApi';
import { destinationsApi } from '../destinations/destinationsApi';

const ETHIOPIA_CENTER = [9.145, 40.4897];
const DEFAULT_ZOOM = 6;
const TILE_URL = import.meta.env.VITE_MAP_TILE_URL || 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png';
const RADIUS_OPTIONS = [20, 50, 100, 200, 500];

const LAYER_OPTIONS = [
  { key: 'attraction', label: 'Attractions' },
  { key: 'accommodation', label: 'Accommodations' },
  { key: 'restaurant', label: 'Restaurants' }
];

function MapViewportSync({ onBoundsChange, onMapClick, pickPointMode, focusCenter, focusZoom }) {
  const map = useMap();

  const reportBounds = useCallback(() => {
    const b = map.getBounds();
    const bbox = [
      b.getWest().toFixed(6),
      b.getSouth().toFixed(6),
      b.getEast().toFixed(6),
      b.getNorth().toFixed(6)
    ].join(',');
    onBoundsChange(bbox);
  }, [map, onBoundsChange]);

  useEffect(() => {
    reportBounds();
  }, [reportBounds]);

  useEffect(() => {
    if (focusCenter) {
      map.flyTo(focusCenter, focusZoom || 9, { duration: 0.6 });
    }
  }, [map, focusCenter, focusZoom]);

  useMapEvents({
    moveend: reportBounds,
    zoomend: reportBounds,
    click: (event) => {
      if (pickPointMode) {
        onMapClick(event.latlng.lat, event.latlng.lng);
      }
    }
  });

  return null;
}

function getPlaceDetailPath(place) {
  if (place.type === 'accommodation') {
    return `/accommodations/${place.slug}`;
  }
  if (place.type === 'restaurant') {
    return `/restaurants/${place.slug}`;
  }
  return `/destinations/${place.slug}`;
}

function getPlaceTypeLabel(place) {
  if (place.type === 'accommodation') {
    return 'Accommodation';
  }
  if (place.type === 'restaurant') {
    return 'Restaurant';
  }
  return 'Attraction';
}

export default function MapPage() {
  const [searchParams] = useSearchParams();
  const initialDestId = searchParams.get('destinationId') || '';

  const [layers, setLayers] = useState(['attraction', 'accommodation', 'restaurant']);
  const [bbox, setBbox] = useState('');
  const [mode, setMode] = useState(initialDestId ? 'destination' : 'bbox');
  const [selectedDestinationId, setSelectedDestinationId] = useState(initialDestId);
  const [customPoint, setCustomPoint] = useState(null);
  const [visitorLocation, setVisitorLocation] = useState(null);
  const [locationError, setLocationError] = useState('');
  const [radiusKm, setRadiusKm] = useState(20);
  const [selectedPlace, setSelectedPlace] = useState(null);
  const [focusCenter, setFocusCenter] = useState(null);
  const [focusZoom, setFocusZoom] = useState(DEFAULT_ZOOM);

  const typesParam = useMemo(() => layers.join(','), [layers]);

  const { data: allDestinationsPage } = useQuery({
    queryKey: ['destinations', 'map-dropdown'],
    queryFn: () => destinationsApi.getDestinations({ page: 1, pageSize: 50, sort: 'name' })
  });

  const allDestinations = allDestinationsPage?.items || [];

  const selectedOriginDestination = useMemo(
    () => allDestinations.find((d) => d.id === selectedDestinationId) || null,
    [allDestinations, selectedDestinationId]
  );

  useEffect(() => {
    if (selectedOriginDestination && mode === 'destination') {
      setFocusCenter([selectedOriginDestination.latitude, selectedOriginDestination.longitude]);
      setFocusZoom(8);
    }
  }, [selectedOriginDestination, mode]);

  const bboxQuery = useQuery({
    queryKey: ['map-places', bbox, typesParam],
    queryFn: () => mapApi.getPlaces({ bbox, types: typesParam }),
    enabled: mode === 'bbox' && layers.length > 0
  });

  const destinationNearbyQuery = useQuery({
    queryKey: ['map-nearby-destination', selectedDestinationId, typesParam, radiusKm],
    queryFn: () =>
      mapApi.getNearbyByDestination(selectedDestinationId, {
        type: typesParam,
        radiusKm
      }),
    enabled: mode === 'destination' && Boolean(selectedDestinationId) && layers.length > 0
  });

  const pointNearbyQuery = useQuery({
    queryKey: ['map-nearby-point', customPoint, typesParam, radiusKm],
    queryFn: () =>
      mapApi.getNearbyByCoordinates({
        lat: customPoint.lat,
        lng: customPoint.lng,
        type: typesParam,
        radiusKm
      }),
    enabled: mode === 'point' && Boolean(customPoint) && layers.length > 0
  });

  const places = useMemo(() => {
    if (layers.length === 0) {
      return [];
    }
    if (mode === 'destination') {
      const nearby = destinationNearbyQuery.data || [];
      if (selectedOriginDestination && layers.includes('attraction')) {
        const originAsPlace = {
          id: selectedOriginDestination.id,
          type: 'attraction',
          slug: selectedOriginDestination.slug,
          name: selectedOriginDestination.name,
          summary: selectedOriginDestination.summary,
          category: selectedOriginDestination.category,
          region: selectedOriginDestination.region,
          city: selectedOriginDestination.city,
          latitude: selectedOriginDestination.latitude,
          longitude: selectedOriginDestination.longitude,
          averageRating: selectedOriginDestination.averageRating,
          reviewCount: selectedOriginDestination.reviewCount,
          imageUrl: selectedOriginDestination.images?.[0]?.url || null,
          imageAlt: selectedOriginDestination.images?.[0]?.altText || selectedOriginDestination.name,
          distanceKm: 0
        };
        return [originAsPlace, ...nearby];
      }
      return nearby;
    }
    if (mode === 'point') {
      return pointNearbyQuery.data || [];
    }
    return bboxQuery.data || [];
  }, [
    layers,
    mode,
    bboxQuery.data,
    destinationNearbyQuery.data,
    pointNearbyQuery.data,
    selectedOriginDestination
  ]);

  const activeQuery =
    mode === 'destination'
      ? destinationNearbyQuery
      : mode === 'point'
        ? pointNearbyQuery
        : bboxQuery;

  const activeCircleCenter = useMemo(() => {
    if (mode === 'destination' && selectedOriginDestination) {
      return [selectedOriginDestination.latitude, selectedOriginDestination.longitude];
    }
    if (mode === 'point' && customPoint) {
      return [customPoint.lat, customPoint.lng];
    }
    return null;
  }, [mode, selectedOriginDestination, customPoint]);

  function toggleLayer(layerKey) {
    setLayers((prev) =>
      prev.includes(layerKey) ? prev.filter((item) => item !== layerKey) : [...prev, layerKey]
    );
  }

  function handleUseMyLocation() {
    setLocationError('');
    if (!navigator.geolocation) {
      setLocationError('Geolocation is not supported by your browser.');
      return;
    }

    navigator.geolocation.getCurrentPosition(
      (position) => {
        const coords = {
          lat: position.coords.latitude,
          lng: position.coords.longitude
        };
        setVisitorLocation(coords);
        setCustomPoint(coords);
        setMode('point');
        setFocusCenter([coords.lat, coords.lng]);
        setFocusZoom(9);
      },
      () => {
        setLocationError('Unable to retrieve your current location.');
      }
    );
  }

  function handleResetView() {
    setMode('bbox');
    setSelectedDestinationId('');
    setCustomPoint(null);
    setSelectedPlace(null);
    setFocusCenter([...ETHIOPIA_CENTER]);
    setFocusZoom(DEFAULT_ZOOM);
  }

  return (
    <div className="mx-auto max-w-7xl px-4 py-8">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-3xl font-bold text-brand-green">Interactive Map Explorer</h1>
          <p className="mt-1 text-sm text-stone-600">
            Explore Ethiopian destinations spatially, toggle map layers, or search within a radius.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          <button
            type="button"
            onClick={handleUseMyLocation}
            className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-xs font-semibold text-stone-700 hover:bg-stone-50"
          >
            Use My Location
          </button>
          <button
            type="button"
            onClick={handleResetView}
            className="rounded-lg bg-brand-green px-3 py-2 text-xs font-semibold text-white hover:opacity-90"
          >
            Reset Ethiopia View
          </button>
        </div>
      </div>

      {locationError && (
        <div className="mt-4 rounded-lg border border-amber-200 bg-amber-50 px-4 py-2 text-xs text-amber-800">
          {locationError}
        </div>
      )}

      <section className="mt-6 grid gap-4 rounded-xl border border-stone-200 bg-white p-4 lg:grid-cols-3">
        <div>
          <p className="text-xs font-semibold uppercase tracking-wide text-stone-500">Map Layers</p>
          <div className="mt-2 flex flex-wrap gap-3">
            {LAYER_OPTIONS.map((layer) => (
              <label key={layer.key} className="flex items-center gap-2 text-sm text-stone-700">
                <input
                  type="checkbox"
                  checked={layers.includes(layer.key)}
                  onChange={() => toggleLayer(layer.key)}
                />
                {layer.label}
              </label>
            ))}
          </div>
        </div>

        <div>
          <p className="text-xs font-semibold uppercase tracking-wide text-stone-500">Search Mode</p>
          <div className="mt-2 flex flex-wrap gap-2">
            <button
              type="button"
              onClick={() => setMode('bbox')}
              className={`rounded-lg px-3 py-1.5 text-xs font-semibold ${
                mode === 'bbox'
                  ? 'bg-brand-green text-white'
                  : 'border border-stone-300 text-stone-700'
              }`}
            >
              Visible Map Area
            </button>
            <button
              type="button"
              onClick={() => setMode('destination')}
              className={`rounded-lg px-3 py-1.5 text-xs font-semibold ${
                mode === 'destination'
                  ? 'bg-brand-green text-white'
                  : 'border border-stone-300 text-stone-700'
              }`}
            >
              Near Destination
            </button>
            <button
              type="button"
              onClick={() => setMode('point')}
              className={`rounded-lg px-3 py-1.5 text-xs font-semibold ${
                mode === 'point'
                  ? 'bg-brand-green text-white'
                  : 'border border-stone-300 text-stone-700'
              }`}
            >
              Pick Point on Map
            </button>
          </div>
        </div>

        <div className="flex flex-wrap items-end gap-3">
          {mode === 'destination' && (
            <div className="min-w-[180px] flex-1">
              <label className="block text-xs font-semibold uppercase tracking-wide text-stone-500">
                Destination
              </label>
              <select
                value={selectedDestinationId}
                onChange={(e) => setSelectedDestinationId(e.target.value)}
                className="mt-1 w-full rounded-lg border border-stone-300 bg-white px-3 py-1.5 text-sm"
              >
                <option value="">Select destination...</option>
                {allDestinations.map((d) => (
                  <option key={d.id} value={d.id}>
                    {d.name}
                  </option>
                ))}
              </select>
            </div>
          )}

          {mode !== 'bbox' && (
            <div>
              <label className="block text-xs font-semibold uppercase tracking-wide text-stone-500">
                Radius
              </label>
              <select
                value={radiusKm}
                onChange={(e) => setRadiusKm(Number(e.target.value))}
                className="mt-1 rounded-lg border border-stone-300 bg-white px-3 py-1.5 text-sm"
              >
                {RADIUS_OPTIONS.map((km) => (
                  <option key={km} value={km}>
                    {km} km
                  </option>
                ))}
              </select>
            </div>
          )}

          {mode === 'point' && !customPoint && (
            <p className="text-xs font-medium text-brand-earth">
              Click anywhere on the map to set the search center.
            </p>
          )}
        </div>
      </section>

      <div className="mt-6 grid gap-6 lg:grid-cols-3">
        <div className="overflow-hidden rounded-xl border border-stone-200 bg-white lg:col-span-2">
          <div className="h-[540px] w-full">
            <MapContainer
              center={ETHIOPIA_CENTER}
              zoom={DEFAULT_ZOOM}
              scrollWheelZoom
              className="h-full w-full"
            >
              <TileLayer
                attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
                url={TILE_URL}
              />

              <MapViewportSync
                onBoundsChange={setBbox}
                pickPointMode={mode === 'point'}
                onMapClick={(lat, lng) => setCustomPoint({ lat, lng })}
                focusCenter={focusCenter}
                focusZoom={focusZoom}
              />

              {activeCircleCenter && (
                <Circle
                  center={activeCircleCenter}
                  radius={radiusKm * 1000}
                  pathOptions={{ color: '#1B4332', fillColor: '#C9972B', fillOpacity: 0.12 }}
                />
              )}

              {visitorLocation && (
                <Marker position={[visitorLocation.lat, visitorLocation.lng]}>
                  <Popup>Your current location</Popup>
                </Marker>
              )}

              <MarkerClusterLayer places={places} onSelectPlace={setSelectedPlace} />
            </MapContainer>
          </div>
        </div>

        <aside className="flex h-[540px] flex-col rounded-xl border border-stone-200 bg-white p-5">
          <div className="flex items-center justify-between gap-2 border-b border-stone-100 pb-3">
            <h2 className="text-base font-bold text-stone-900">
              Places ({places.length})
            </h2>
            {activeQuery.isFetching && (
              <span className="text-xs text-stone-500">Updating...</span>
            )}
          </div>

          {selectedPlace && (
            <div className="mt-3 rounded-lg border border-brand-gold bg-brand-cream p-3 text-xs">
              <p className="font-semibold uppercase text-brand-earth">
                {getPlaceTypeLabel(selectedPlace)} · {selectedPlace.category} - {selectedPlace.region}
              </p>
              <p className="mt-1 text-sm font-bold text-stone-900">{selectedPlace.name}</p>
              <p className="mt-1 text-stone-600">{selectedPlace.summary}</p>
              {selectedPlace.type === 'accommodation' && selectedPlace.priceMin !== null && selectedPlace.priceMin !== undefined && (
                <p className="mt-1 font-semibold text-brand-green">
                  {selectedPlace.priceMin} - {selectedPlace.priceMax} {selectedPlace.currency} / night
                </p>
              )}
              {selectedPlace.type === 'restaurant' && selectedPlace.priceLevel && (
                <p className="mt-1 font-semibold text-brand-green">
                  Price: {'$'.repeat(selectedPlace.priceLevel)}
                </p>
              )}
              <div className="mt-2 flex flex-wrap gap-3 font-semibold">
                <Link
                  to={getPlaceDetailPath(selectedPlace)}
                  className="text-brand-green hover:underline"
                >
                  View Details
                </Link>
                <a
                  href={`https://www.google.com/maps/dir/?api=1&destination=${selectedPlace.latitude},${selectedPlace.longitude}`}
                  target="_blank"
                  rel="noreferrer"
                  className="text-brand-earth hover:underline"
                >
                  Directions
                </a>
                {selectedPlace.type === 'attraction' && (
                  <button
                    type="button"
                    onClick={() => {
                      setSelectedDestinationId(selectedPlace.id);
                      setMode('destination');
                    }}
                    className="text-stone-700 hover:underline"
                  >
                    Find Nearby
                  </button>
                )}
              </div>
            </div>
          )}

          {activeQuery.isError && (
            <p className="mt-4 text-xs text-red-700">{activeQuery.error.message}</p>
          )}

          <div className="mt-3 flex-1 space-y-3 overflow-y-auto pr-1">
            {places.length === 0 ? (
              <p className="text-sm text-stone-500">
                No places found for the current layers and area.
              </p>
            ) : (
              places.map((place) => (
                <div
                  key={place.id}
                  className="rounded-lg border border-stone-200 p-3 text-sm hover:border-brand-gold"
                >
                  <div className="flex items-start justify-between gap-2">
                    <button
                      type="button"
                      onClick={() => {
                        setSelectedPlace(place);
                        setFocusCenter([place.latitude, place.longitude]);
                        setFocusZoom(10);
                      }}
                      className="text-left font-bold text-brand-green hover:underline"
                    >
                      {place.name}
                    </button>
                    {place.distanceKm !== null && place.distanceKm !== undefined && (
                      <span className="shrink-0 text-xs font-semibold text-stone-600">
                        {place.distanceKm} km
                      </span>
                    )}
                  </div>
                  <p className="mt-0.5 text-xs text-stone-500">
                    {getPlaceTypeLabel(place)} · {place.category} - {place.region}
                  </p>
                  {place.type === 'accommodation' && place.priceMin !== null && place.priceMin !== undefined && (
                    <p className="mt-0.5 text-xs font-medium text-brand-earth">
                      {place.priceMin} - {place.priceMax} {place.currency} / night
                    </p>
                  )}
                  {place.type === 'restaurant' && place.priceLevel && (
                    <p className="mt-0.5 text-xs font-medium text-brand-earth">
                      Price: {'$'.repeat(place.priceLevel)}
                    </p>
                  )}
                  <div className="mt-2 flex gap-3 text-xs font-semibold">
                    <Link
                      to={getPlaceDetailPath(place)}
                      className="text-brand-green hover:underline"
                    >
                      Details
                    </Link>
                    <a
                      href={`https://www.google.com/maps/dir/?api=1&destination=${place.latitude},${place.longitude}`}
                      target="_blank"
                      rel="noreferrer"
                      className="text-brand-earth hover:underline"
                    >
                      Directions
                    </a>
                  </div>
                </div>
              ))
            )}
          </div>
        </aside>
      </div>
    </div>
  );
}
