using UnityEngine;

/// Facts shown on the planet info card. Art is loaded from Resources/PlanetArt.
public class PlanetInfo
{
    public string key;          // matches the scene object name (case-insensitive prefix)
    public string name;
    public string kind;         // "Star", "Rocky planet", ...
    public string tagline;
    public Color accent;
    public string art;          // Resources/PlanetArt/<art>
    public string[,] stats;     // label, value
    public string fact;

    static Sprite[] artCache;

    public Sprite Art
    {
        get { return string.IsNullOrEmpty(art) ? null : Resources.Load<Sprite>("PlanetArt/" + art); }
    }

    static Color C(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

    public static readonly PlanetInfo[] All =
    {
        new PlanetInfo { key = "Sun", name = "Sun", kind = "G-type star", tagline = "The star at the heart of our solar system", accent = C("#FFB347"), art = "sun",
            stats = new string[,] { {"Diameter","1,392,700 km"}, {"Mass","333,000 Earths"}, {"Surface","5,500 °C"}, {"Core","15 million °C"}, {"Rotation","25–35 days"}, {"Age","4.6 billion yrs"} },
            fact = "The Sun holds 99.8% of all the mass in the solar system. Its light takes about 8 minutes 20 seconds to reach Earth." },

        new PlanetInfo { key = "Mercury", name = "Mercury", kind = "Rocky planet", tagline = "Smallest planet and closest to the Sun", accent = C("#B9B0A6"), art = "mercury",
            stats = new string[,] { {"Diameter","4,880 km"}, {"From Sun","57.9 M km"}, {"Year","88 days"}, {"Day","59 Earth days"}, {"Gravity","3.7 m/s²"}, {"Moons","0"} },
            fact = "With almost no atmosphere, Mercury swings from 430 °C in daylight to −180 °C at night." },

        new PlanetInfo { key = "Venus", name = "Venus", kind = "Rocky planet", tagline = "The hottest planet, wrapped in thick clouds", accent = C("#E8C27A"), art = "venus",
            stats = new string[,] { {"Diameter","12,104 km"}, {"From Sun","108.2 M km"}, {"Year","225 days"}, {"Day","243 days (backwards)"}, {"Surface","~465 °C"}, {"Moons","0"} },
            fact = "A day on Venus is longer than its year, and it spins backwards, so the Sun rises in the west." },

        new PlanetInfo { key = "Earth", name = "Earth", kind = "Rocky planet", tagline = "Our home: the only known world with life", accent = C("#4FA3FF"), art = "earth",
            stats = new string[,] { {"Diameter","12,742 km"}, {"From Sun","149.6 M km"}, {"Year","365.25 days"}, {"Day","23 h 56 m"}, {"Gravity","9.8 m/s²"}, {"Moons","1"} },
            fact = "About 71% of Earth is covered by water, and it is the densest planet in the solar system." },

        new PlanetInfo { key = "Moon", name = "Moon", kind = "Natural satellite", tagline = "Earth's companion, slowly drifting away", accent = C("#D6D6D6"), art = "moon",
            stats = new string[,] { {"Diameter","3,474 km"}, {"From Earth","384,400 km"}, {"Orbit","27.3 days"}, {"Gravity","1.62 m/s²"}, {"Surface","−173 to 127 °C"}, {"Visits","12 astronauts"} },
            fact = "The Moon always shows Earth the same face, and moves about 3.8 cm farther away every year." },

        new PlanetInfo { key = "Mars", name = "Mars", kind = "Rocky planet", tagline = "The red planet of dust storms and giant volcanoes", accent = C("#FF6B4A"), art = "mars",
            stats = new string[,] { {"Diameter","6,779 km"}, {"From Sun","227.9 M km"}, {"Year","687 days"}, {"Day","24 h 37 m"}, {"Gravity","3.7 m/s²"}, {"Moons","2"} },
            fact = "Mars hosts Olympus Mons, the tallest volcano known — nearly three times the height of Everest." },

        new PlanetInfo { key = "Jupiter", name = "Jupiter", kind = "Gas giant", tagline = "The giant: bigger than all other planets combined", accent = C("#E0A96D"), art = "jupiter",
            stats = new string[,] { {"Diameter","139,820 km"}, {"From Sun","778.5 M km"}, {"Year","11.9 years"}, {"Day","9 h 56 m"}, {"Gravity","24.8 m/s²"}, {"Moons","95"} },
            fact = "Jupiter's Great Red Spot is a storm wider than Earth that has been raging for over 350 years." },

        new PlanetInfo { key = "Saturn", name = "Saturn", kind = "Gas giant", tagline = "The ringed jewel of the solar system", accent = C("#F2D49B"), art = "saturn",
            stats = new string[,] { {"Diameter","116,460 km"}, {"From Sun","1.43 B km"}, {"Year","29.5 years"}, {"Day","10 h 33 m"}, {"Gravity","10.4 m/s²"}, {"Moons","146"} },
            fact = "Saturn is so light for its size that it would float in a bathtub big enough to hold it." },

        new PlanetInfo { key = "Uranus", name = "Uranus", kind = "Ice giant", tagline = "The sideways planet that rolls around the Sun", accent = C("#7FE3F0"), art = "uranus",
            stats = new string[,] { {"Diameter","50,724 km"}, {"From Sun","2.87 B km"}, {"Year","84 years"}, {"Day","17 h 14 m"}, {"Gravity","8.7 m/s²"}, {"Moons","28"} },
            fact = "Uranus is tilted about 98°, so each pole gets around 42 years of sunlight followed by 42 years of darkness." },

        new PlanetInfo { key = "Neptune", name = "Neptune", kind = "Ice giant", tagline = "The windiest world, far out in the dark", accent = C("#4F7BFF"), art = "neptune",
            stats = new string[,] { {"Diameter","49,244 km"}, {"From Sun","4.5 B km"}, {"Year","165 years"}, {"Day","16 h 6 m"}, {"Gravity","11.2 m/s²"}, {"Moons","16"} },
            fact = "Neptune's winds reach about 2,100 km/h, the fastest measured anywhere in the solar system." },

        new PlanetInfo { key = "Pluto", name = "Pluto", kind = "Dwarf planet", tagline = "A small icy world in the Kuiper Belt", accent = C("#C9A98A"), art = "pluto",
            stats = new string[,] { {"Diameter","2,377 km"}, {"From Sun","5.9 B km"}, {"Year","248 years"}, {"Day","6.4 days"}, {"Gravity","0.62 m/s²"}, {"Moons","5"} },
            fact = "Pluto has a huge heart-shaped glacier of frozen nitrogen, nicknamed Tombaugh Regio." },
    };
}
