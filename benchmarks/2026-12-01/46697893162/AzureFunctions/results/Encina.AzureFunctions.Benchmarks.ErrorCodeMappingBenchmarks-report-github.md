```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.83 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 15.31 ns |  0.029 ns | 0.024 ns |  1.36 |    0.03 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 17.51 ns |  0.038 ns | 0.030 ns |  1.55 |    0.03 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 13.48 ns |  0.057 ns | 0.053 ns |  1.19 |    0.02 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 15.01 ns |  0.044 ns | 0.039 ns |  1.33 |    0.03 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 52.58 ns |  0.242 ns | 0.189 ns |  4.66 |    0.09 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 66.56 ns |  0.651 ns | 0.609 ns |  5.90 |    0.13 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     | 11.29 ns |  0.223 ns | 0.229 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     | 12.61 ns |  0.162 ns | 0.143 ns |  1.12 |    0.03 |         - |          NA |
|                                 |            |                |             |             |          |           |          |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           | 15.32 ns |  0.986 ns | 0.054 ns |  1.35 |    0.04 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 17.18 ns |  0.646 ns | 0.035 ns |  1.51 |    0.04 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           | 13.55 ns |  3.423 ns | 0.188 ns |  1.19 |    0.04 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           | 15.40 ns |  2.633 ns | 0.144 ns |  1.35 |    0.04 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 54.74 ns | 38.789 ns | 2.126 ns |  4.81 |    0.21 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 65.80 ns | 19.732 ns | 1.082 ns |  5.78 |    0.18 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           | 11.39 ns |  6.430 ns | 0.352 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           | 12.66 ns |  1.234 ns | 0.068 ns |  1.11 |    0.03 |         - |          NA |
