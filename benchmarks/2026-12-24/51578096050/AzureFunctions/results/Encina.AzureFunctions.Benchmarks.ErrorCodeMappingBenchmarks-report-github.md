```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 12.628 ns | 0.0125 ns | 0.0111 ns |  1.44 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 14.236 ns | 0.0437 ns | 0.0387 ns |  1.63 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 10.381 ns | 0.0130 ns | 0.0102 ns |  1.19 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 11.780 ns | 0.0467 ns | 0.0414 ns |  1.35 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 42.476 ns | 0.1508 ns | 0.1337 ns |  4.86 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 51.393 ns | 0.0801 ns | 0.0625 ns |  5.88 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  8.747 ns | 0.0055 ns | 0.0043 ns |  1.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  9.872 ns | 0.0537 ns | 0.0476 ns |  1.13 |         - |          NA |
|                                 |            |                |             |             |           |           |           |       |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           | 12.681 ns | 2.1007 ns | 0.1151 ns |  1.45 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 14.295 ns | 0.5215 ns | 0.0286 ns |  1.63 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           | 10.381 ns | 0.0111 ns | 0.0006 ns |  1.19 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           | 11.755 ns | 0.0993 ns | 0.0054 ns |  1.34 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 42.949 ns | 1.0482 ns | 0.0575 ns |  4.91 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 51.699 ns | 0.7682 ns | 0.0421 ns |  5.90 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  8.756 ns | 0.1154 ns | 0.0063 ns |  1.00 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  9.887 ns | 0.8322 ns | 0.0456 ns |  1.13 |         - |          NA |
