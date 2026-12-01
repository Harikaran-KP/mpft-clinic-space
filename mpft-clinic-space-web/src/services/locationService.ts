export type Building = { id: number; name: string }
export type Site = { id: number; name: string; buildings: Building[] }
export type Region = { id: number; name: string; sites: Site[] }

export async function getLocations(): Promise<Region[]> {
  const response = await fetch('/api/locations')
  if (!response.ok) throw new Error('Could not load locations.')
  return response.json()
}
