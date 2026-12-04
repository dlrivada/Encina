```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.12 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     |  9.190 ns |  0.1795 ns | 0.2516 ns |  9.190 ns |  1.48 |    0.05 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 10.860 ns |  0.2168 ns | 0.1922 ns | 10.868 ns |  1.75 |    0.05 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  6.645 ns |  0.1305 ns | 0.1282 ns |  6.624 ns |  1.07 |    0.03 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  7.297 ns |  0.1414 ns | 0.2072 ns |  7.245 ns |  1.18 |    0.04 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  8.757 ns |  0.1727 ns | 0.3328 ns |  8.605 ns |  1.41 |    0.06 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 32.542 ns |  0.6340 ns | 0.9681 ns | 32.266 ns |  5.26 |    0.19 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 36.574 ns |  0.7085 ns | 0.8701 ns | 36.306 ns |  5.91 |    0.19 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  6.194 ns |  0.1234 ns | 0.1469 ns |  6.134 ns |  1.00 |    0.00 |         - |          NA |
|                                 |            |                |             |             |           |            |           |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           |  9.899 ns | 21.5763 ns | 1.1827 ns |  9.278 ns |  1.59 |    0.17 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 10.799 ns |  3.5937 ns | 0.1970 ns | 10.897 ns |  1.73 |    0.05 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  6.836 ns |  0.5329 ns | 0.0292 ns |  6.846 ns |  1.10 |    0.03 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  7.491 ns |  5.7549 ns | 0.3154 ns |  7.361 ns |  1.20 |    0.05 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           |  8.359 ns |  0.4224 ns | 0.0232 ns |  8.362 ns |  1.34 |    0.03 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 31.967 ns | 10.8883 ns | 0.5968 ns | 31.850 ns |  5.13 |    0.15 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 36.485 ns | 13.0107 ns | 0.7132 ns | 36.559 ns |  5.86 |    0.17 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  6.232 ns |  3.2549 ns | 0.1784 ns |  6.195 ns |  1.00 |    0.00 |         - |          NA |
