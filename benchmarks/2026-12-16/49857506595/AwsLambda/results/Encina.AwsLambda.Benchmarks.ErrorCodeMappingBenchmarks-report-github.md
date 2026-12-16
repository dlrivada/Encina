```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.79GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 10.798 ns |  0.2009 ns | 0.1677 ns |  1.45 |    0.03 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 12.005 ns |  0.1876 ns | 0.2085 ns |  1.61 |    0.04 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  8.058 ns |  0.0453 ns | 0.0354 ns |  1.08 |    0.02 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  8.418 ns |  0.0338 ns | 0.0264 ns |  1.13 |    0.02 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  9.605 ns |  0.1690 ns | 0.1411 ns |  1.29 |    0.03 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 35.342 ns |  0.3057 ns | 0.2386 ns |  4.74 |    0.08 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 42.600 ns |  0.2048 ns | 0.1710 ns |  5.71 |    0.09 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  7.458 ns |  0.1176 ns | 0.1155 ns |  1.00 |    0.00 |         - |          NA |
|                                 |            |                |             |             |           |            |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           | 11.130 ns |  5.6398 ns | 0.3091 ns |  1.34 |    0.06 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 12.955 ns |  9.2557 ns | 0.5073 ns |  1.56 |    0.08 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  8.876 ns |  2.4025 ns | 0.1317 ns |  1.07 |    0.04 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  9.776 ns |  8.4296 ns | 0.4621 ns |  1.17 |    0.06 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           | 11.230 ns | 11.1093 ns | 0.6089 ns |  1.35 |    0.08 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 36.292 ns |  5.4393 ns | 0.2981 ns |  4.36 |    0.16 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 41.784 ns |  2.6129 ns | 0.1432 ns |  5.02 |    0.19 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  8.335 ns |  6.3255 ns | 0.3467 ns |  1.00 |    0.00 |         - |          NA |
