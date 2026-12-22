using System.Runtime.CompilerServices;

// Lets the tests replace the clock. Game code cannot do this.
[assembly: InternalsVisibleTo("Soroka.Core.Tests")]
