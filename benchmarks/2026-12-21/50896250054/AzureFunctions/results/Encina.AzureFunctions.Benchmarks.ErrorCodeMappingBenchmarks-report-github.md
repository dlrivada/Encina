```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.41 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     |  7.936 ns |  0.1089 ns | 0.0965 ns |  1.34 |    0.04 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     |  9.167 ns |  0.0928 ns | 0.0823 ns |  1.55 |    0.05 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  6.902 ns |  0.1110 ns | 0.1038 ns |  1.17 |    0.04 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  7.982 ns |  0.1289 ns | 0.1143 ns |  1.35 |    0.04 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 27.294 ns |  0.5446 ns | 0.5827 ns |  4.62 |    0.17 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 34.533 ns |  0.6677 ns | 0.6857 ns |  5.84 |    0.21 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  5.915 ns |  0.1167 ns | 0.1782 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  6.719 ns |  0.0802 ns | 0.0750 ns |  1.14 |    0.04 |         - |          NA |
|                                 |            |                |             |             |           |            |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           |  8.242 ns |  2.4181 ns | 0.1325 ns |  1.37 |    0.02 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           |  9.221 ns |  0.6123 ns | 0.0336 ns |  1.53 |    0.01 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  6.901 ns |  2.2919 ns | 0.1256 ns |  1.15 |    0.02 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           |  7.982 ns |  0.5308 ns | 0.0291 ns |  1.33 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 27.181 ns |  8.9278 ns | 0.4894 ns |  4.52 |    0.07 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 35.003 ns | 13.4879 ns | 0.7393 ns |  5.82 |    0.11 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  6.016 ns |  0.6493 ns | 0.0356 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  6.714 ns |  0.6484 ns | 0.0355 ns |  1.12 |    0.01 |         - |          NA |
