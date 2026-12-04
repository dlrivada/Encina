```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.91 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     |  8.700 ns |  0.1650 ns | 0.1543 ns |  1.47 |    0.04 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 10.305 ns |  0.1898 ns | 0.1482 ns |  1.74 |    0.04 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  6.962 ns |  0.1388 ns | 0.2119 ns |  1.18 |    0.04 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  8.049 ns |  0.1605 ns | 0.3131 ns |  1.36 |    0.06 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 30.948 ns |  0.6165 ns | 1.2169 ns |  5.24 |    0.22 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 38.256 ns |  0.7620 ns | 1.5393 ns |  6.47 |    0.28 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  5.912 ns |  0.1141 ns | 0.1121 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  6.681 ns |  0.1318 ns | 0.2343 ns |  1.13 |    0.04 |         - |          NA |
|                                 |            |                |             |             |           |            |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           |  9.039 ns |  3.9267 ns | 0.2152 ns |  1.54 |    0.05 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 10.287 ns |  3.5289 ns | 0.1934 ns |  1.75 |    0.05 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  6.912 ns |  1.2290 ns | 0.0674 ns |  1.18 |    0.03 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           |  8.261 ns |  7.0987 ns | 0.3891 ns |  1.41 |    0.07 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 31.764 ns | 12.0443 ns | 0.6602 ns |  5.41 |    0.17 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 34.325 ns |  1.8022 ns | 0.0988 ns |  5.84 |    0.15 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  5.878 ns |  3.0786 ns | 0.1687 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  7.091 ns |  3.2160 ns | 0.1763 ns |  1.21 |    0.04 |         - |          NA |
