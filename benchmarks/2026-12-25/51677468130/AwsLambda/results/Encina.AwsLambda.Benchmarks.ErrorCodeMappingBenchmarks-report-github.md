```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     |  9.635 ns | 0.1288 ns | 0.1205 ns |  9.633 ns |  1.37 |    0.03 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 11.362 ns | 0.1481 ns | 0.1385 ns | 11.307 ns |  1.61 |    0.03 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  7.851 ns | 0.0588 ns | 0.0550 ns |  7.876 ns |  1.12 |    0.02 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  8.175 ns | 0.0817 ns | 0.0725 ns |  8.195 ns |  1.16 |    0.02 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  9.367 ns | 0.0766 ns | 0.0679 ns |  9.362 ns |  1.33 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 34.276 ns | 0.3721 ns | 0.3481 ns | 34.340 ns |  4.87 |    0.09 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 39.964 ns | 0.5782 ns | 0.5126 ns | 39.894 ns |  5.68 |    0.11 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  7.041 ns | 0.1176 ns | 0.1100 ns |  7.035 ns |  1.00 |    0.00 |         - |          NA |
|                                 |            |                |             |             |           |           |           |           |       |         |           |             |
| MapAuthorizationUnauthenticated | MediumRun  | 15             | 2           | 10          |  9.841 ns | 0.1474 ns | 0.2161 ns |  9.818 ns |  1.42 |    0.04 |         - |          NA |
| MapAuthorizationForbidden       | MediumRun  | 15             | 2           | 10          | 11.256 ns | 0.1287 ns | 0.1887 ns | 11.281 ns |  1.63 |    0.04 |         - |          NA |
| MapNotFoundError                | MediumRun  | 15             | 2           | 10          |  7.630 ns | 0.1371 ns | 0.2009 ns |  7.734 ns |  1.10 |    0.04 |         - |          NA |
| MapConflictError                | MediumRun  | 15             | 2           | 10          | 15.004 ns | 4.7093 ns | 6.7539 ns | 20.172 ns |  2.17 |    0.96 |         - |          NA |
| MapUnknownError                 | MediumRun  | 15             | 2           | 10          |  9.872 ns | 0.0796 ns | 0.1142 ns |  9.863 ns |  1.43 |    0.03 |         - |          NA |
| MapMultipleValidationErrors     | MediumRun  | 15             | 2           | 10          | 32.476 ns | 0.5300 ns | 0.7768 ns | 32.425 ns |  4.69 |    0.15 |         - |          NA |
| MapMixedErrors                  | MediumRun  | 15             | 2           | 10          | 41.485 ns | 0.3630 ns | 0.5206 ns | 41.419 ns |  5.99 |    0.15 |         - |          NA |
| MapValidationError              | MediumRun  | 15             | 2           | 10          |  6.926 ns | 0.1014 ns | 0.1486 ns |  6.898 ns |  1.00 |    0.00 |         - |          NA |
