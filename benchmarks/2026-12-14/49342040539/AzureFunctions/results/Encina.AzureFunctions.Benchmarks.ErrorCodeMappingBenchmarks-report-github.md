```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.69 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 12.700 ns |  0.0698 ns | 0.0653 ns |  1.42 |    0.02 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 14.284 ns |  0.0487 ns | 0.0455 ns |  1.60 |    0.02 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 10.438 ns |  0.0599 ns | 0.0560 ns |  1.17 |    0.02 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 11.871 ns |  0.1103 ns | 0.1031 ns |  1.33 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 42.822 ns |  0.2400 ns | 0.2004 ns |  4.78 |    0.07 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 51.635 ns |  0.1488 ns | 0.1242 ns |  5.77 |    0.08 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  8.956 ns |  0.1421 ns | 0.1329 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  9.961 ns |  0.0976 ns | 0.0865 ns |  1.11 |    0.02 |         - |          NA |
|                                 |            |                |             |             |           |            |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           | 12.744 ns |  2.1090 ns | 0.1156 ns |  1.42 |    0.02 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 14.363 ns |  3.3280 ns | 0.1824 ns |  1.60 |    0.03 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           | 10.467 ns |  1.0322 ns | 0.0566 ns |  1.16 |    0.02 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           | 11.820 ns |  1.2141 ns | 0.0666 ns |  1.31 |    0.02 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 42.837 ns |  9.2572 ns | 0.5074 ns |  4.76 |    0.08 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 52.470 ns | 14.3525 ns | 0.7867 ns |  5.83 |    0.11 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  8.995 ns |  2.6979 ns | 0.1479 ns |  1.00 |    0.00 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  9.984 ns |  3.2522 ns | 0.1783 ns |  1.11 |    0.02 |         - |          NA |
