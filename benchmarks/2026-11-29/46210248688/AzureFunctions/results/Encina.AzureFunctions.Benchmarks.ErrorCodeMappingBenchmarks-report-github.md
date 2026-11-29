```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 12.500 ns | 0.0533 ns | 0.0498 ns | 12.474 ns |  1.45 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 13.775 ns | 0.0160 ns | 0.0125 ns | 13.774 ns |  1.59 |    0.00 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 10.358 ns | 0.0120 ns | 0.0106 ns | 10.356 ns |  1.20 |    0.00 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 11.756 ns | 0.0556 ns | 0.0493 ns | 11.733 ns |  1.36 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 47.224 ns | 0.2368 ns | 0.2215 ns | 47.239 ns |  5.46 |    0.03 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 56.996 ns | 0.0642 ns | 0.0536 ns | 56.995 ns |  6.60 |    0.01 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  8.641 ns | 0.0087 ns | 0.0077 ns |  8.641 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  9.811 ns | 0.0075 ns | 0.0059 ns |  9.813 ns |  1.14 |    0.00 |         - |          NA |
|                                 |            |                |             |             |           |           |           |           |       |         |           |             |
| MapAuthorizationUnauthenticated | MediumRun  | 15             | 2           | 10          | 12.502 ns | 0.0370 ns | 0.0531 ns | 12.482 ns |  1.44 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | MediumRun  | 15             | 2           | 10          | 13.844 ns | 0.1231 ns | 0.1726 ns | 13.727 ns |  1.60 |    0.02 |         - |          NA |
| MapConflictError                | MediumRun  | 15             | 2           | 10          | 10.380 ns | 0.0330 ns | 0.0473 ns | 10.356 ns |  1.20 |    0.01 |         - |          NA |
| MapUnknownError                 | MediumRun  | 15             | 2           | 10          | 11.945 ns | 0.0464 ns | 0.0680 ns | 11.953 ns |  1.38 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | MediumRun  | 15             | 2           | 10          | 47.322 ns | 0.2760 ns | 0.4046 ns | 47.445 ns |  5.47 |    0.05 |         - |          NA |
| MapMixedErrors                  | MediumRun  | 15             | 2           | 10          | 57.540 ns | 0.1420 ns | 0.1991 ns | 57.476 ns |  6.65 |    0.04 |         - |          NA |
| MapValidationError              | MediumRun  | 15             | 2           | 10          |  8.654 ns | 0.0273 ns | 0.0382 ns |  8.641 ns |  1.00 |    0.01 |         - |          NA |
| MapNotFoundError                | MediumRun  | 15             | 2           | 10          |  9.871 ns | 0.0480 ns | 0.0704 ns |  9.826 ns |  1.14 |    0.01 |         - |          NA |
