```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.67 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     |  9.163 ns |  0.0741 ns | 0.0657 ns |  1.48 |    0.02 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 11.006 ns |  0.1497 ns | 0.1327 ns |  1.78 |    0.03 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  7.320 ns |  0.0979 ns | 0.0764 ns |  1.18 |    0.02 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  8.558 ns |  0.1194 ns | 0.1117 ns |  1.38 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 32.483 ns |  0.3517 ns | 0.3118 ns |  5.24 |    0.07 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 37.100 ns |  0.3383 ns | 0.2641 ns |  5.99 |    0.07 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  6.195 ns |  0.0798 ns | 0.0666 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  6.778 ns |  0.0732 ns | 0.0649 ns |  1.09 |    0.02 |         - |          NA |
|                                 |            |                |             |             |           |            |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           |  9.467 ns |  1.0473 ns | 0.0574 ns |  1.54 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 10.918 ns |  1.1302 ns | 0.0619 ns |  1.77 |    0.01 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  7.471 ns |  3.9997 ns | 0.2192 ns |  1.21 |    0.03 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           |  8.644 ns |  6.0516 ns | 0.3317 ns |  1.40 |    0.05 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 32.680 ns | 24.7745 ns | 1.3580 ns |  5.31 |    0.19 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 36.563 ns |  8.5411 ns | 0.4682 ns |  5.94 |    0.07 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  6.155 ns |  0.4424 ns | 0.0242 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  7.156 ns |  4.8611 ns | 0.2665 ns |  1.16 |    0.04 |         - |          NA |
