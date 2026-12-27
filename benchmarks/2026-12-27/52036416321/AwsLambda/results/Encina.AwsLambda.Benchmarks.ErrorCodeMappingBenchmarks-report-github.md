```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 12.660 ns | 0.0159 ns | 0.0133 ns | 12.654 ns |  1.41 |    0.00 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 14.233 ns | 0.0318 ns | 0.0265 ns | 14.223 ns |  1.58 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  9.836 ns | 0.0078 ns | 0.0065 ns |  9.837 ns |  1.09 |    0.00 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 10.387 ns | 0.0136 ns | 0.0106 ns | 10.388 ns |  1.15 |    0.00 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 11.783 ns | 0.0465 ns | 0.0435 ns | 11.757 ns |  1.31 |    0.00 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 42.374 ns | 0.0368 ns | 0.0287 ns | 42.361 ns |  4.71 |    0.01 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 51.563 ns | 0.2287 ns | 0.1910 ns | 51.492 ns |  5.73 |    0.02 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  9.006 ns | 0.0098 ns | 0.0082 ns |  9.005 ns |  1.00 |    0.00 |         - |          NA |
|                                 |            |                |             |             |           |           |           |           |       |         |           |             |
| MapAuthorizationUnauthenticated | MediumRun  | 15             | 2           | 10          | 12.653 ns | 0.0360 ns | 0.0505 ns | 12.629 ns |  1.44 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | MediumRun  | 15             | 2           | 10          | 14.239 ns | 0.0272 ns | 0.0407 ns | 14.218 ns |  1.62 |    0.01 |         - |          NA |
| MapNotFoundError                | MediumRun  | 15             | 2           | 10          |  9.860 ns | 0.0322 ns | 0.0440 ns |  9.841 ns |  1.13 |    0.01 |         - |          NA |
| MapConflictError                | MediumRun  | 15             | 2           | 10          | 10.408 ns | 0.0222 ns | 0.0304 ns | 10.395 ns |  1.19 |    0.01 |         - |          NA |
| MapUnknownError                 | MediumRun  | 15             | 2           | 10          | 11.752 ns | 0.0052 ns | 0.0070 ns | 11.752 ns |  1.34 |    0.00 |         - |          NA |
| MapMultipleValidationErrors     | MediumRun  | 15             | 2           | 10          | 42.497 ns | 0.1021 ns | 0.1528 ns | 42.412 ns |  4.85 |    0.02 |         - |          NA |
| MapMixedErrors                  | MediumRun  | 15             | 2           | 10          | 51.423 ns | 0.0635 ns | 0.0931 ns | 51.385 ns |  5.87 |    0.02 |         - |          NA |
| MapValidationError              | MediumRun  | 15             | 2           | 10          |  8.764 ns | 0.0223 ns | 0.0298 ns |  8.750 ns |  1.00 |    0.00 |         - |          NA |
