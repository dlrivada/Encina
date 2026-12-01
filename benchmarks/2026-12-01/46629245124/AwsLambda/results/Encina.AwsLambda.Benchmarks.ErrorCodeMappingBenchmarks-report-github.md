```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.03 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     | 12.665 ns | 0.0623 ns | 0.0552 ns |  1.44 |    0.01 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 14.285 ns | 0.0715 ns | 0.0669 ns |  1.62 |    0.01 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  9.859 ns | 0.0497 ns | 0.0465 ns |  1.12 |    0.01 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     | 10.381 ns | 0.0118 ns | 0.0092 ns |  1.18 |    0.01 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     | 11.781 ns | 0.0353 ns | 0.0330 ns |  1.34 |    0.01 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 42.392 ns | 0.0772 ns | 0.0603 ns |  4.82 |    0.03 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 51.591 ns | 0.1759 ns | 0.1645 ns |  5.87 |    0.04 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  8.792 ns | 0.0532 ns | 0.0471 ns |  1.00 |    0.00 |         - |          NA |
|                                 |            |                |             |             |           |           |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           | 12.654 ns | 0.9913 ns | 0.0543 ns |  1.41 |    0.03 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 14.222 ns | 0.0490 ns | 0.0027 ns |  1.58 |    0.04 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  9.841 ns | 0.1447 ns | 0.0079 ns |  1.09 |    0.02 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           | 10.647 ns | 6.3937 ns | 0.3505 ns |  1.18 |    0.04 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           | 11.776 ns | 1.0492 ns | 0.0575 ns |  1.31 |    0.03 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 42.576 ns | 3.4874 ns | 0.1912 ns |  4.73 |    0.11 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 51.347 ns | 0.4218 ns | 0.0231 ns |  5.70 |    0.13 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  9.009 ns | 4.2878 ns | 0.2350 ns |  1.00 |    0.00 |         - |          NA |
