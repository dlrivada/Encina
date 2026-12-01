```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.11 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                          | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|-------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| MapAuthorizationUnauthenticated | DefaultJob | Default        | Default     | Default     |  8.745 ns |  0.1689 ns | 0.1658 ns |  1.17 |    0.02 |         - |          NA |
| MapAuthorizationForbidden       | DefaultJob | Default        | Default     | Default     | 10.386 ns |  0.1703 ns | 0.1673 ns |  1.39 |    0.02 |         - |          NA |
| MapNotFoundError                | DefaultJob | Default        | Default     | Default     |  6.420 ns |  0.1248 ns | 0.1167 ns |  0.86 |    0.02 |         - |          NA |
| MapConflictError                | DefaultJob | Default        | Default     | Default     |  6.766 ns |  0.0422 ns | 0.0374 ns |  0.91 |    0.01 |         - |          NA |
| MapUnknownError                 | DefaultJob | Default        | Default     | Default     |  7.989 ns |  0.1525 ns | 0.1872 ns |  1.07 |    0.03 |         - |          NA |
| MapMultipleValidationErrors     | DefaultJob | Default        | Default     | Default     | 30.217 ns |  0.3075 ns | 0.2567 ns |  4.06 |    0.04 |         - |          NA |
| MapMixedErrors                  | DefaultJob | Default        | Default     | Default     | 34.937 ns |  0.4612 ns | 0.4088 ns |  4.69 |    0.06 |         - |          NA |
| MapValidationError              | DefaultJob | Default        | Default     | Default     |  7.446 ns |  0.0472 ns | 0.0369 ns |  1.00 |    0.00 |         - |          NA |
|                                 |            |                |             |             |           |            |           |       |         |           |             |
| MapAuthorizationUnauthenticated | ShortRun   | 3              | 1           | 3           |  8.959 ns |  2.2020 ns | 0.1207 ns |  1.54 |    0.03 |         - |          NA |
| MapAuthorizationForbidden       | ShortRun   | 3              | 1           | 3           | 10.284 ns |  4.5202 ns | 0.2478 ns |  1.77 |    0.04 |         - |          NA |
| MapNotFoundError                | ShortRun   | 3              | 1           | 3           |  6.903 ns |  6.9014 ns | 0.3783 ns |  1.19 |    0.06 |         - |          NA |
| MapConflictError                | ShortRun   | 3              | 1           | 3           |  7.156 ns |  2.9364 ns | 0.1610 ns |  1.23 |    0.03 |         - |          NA |
| MapUnknownError                 | ShortRun   | 3              | 1           | 3           |  8.201 ns |  2.0134 ns | 0.1104 ns |  1.41 |    0.03 |         - |          NA |
| MapMultipleValidationErrors     | ShortRun   | 3              | 1           | 3           | 31.056 ns | 15.8011 ns | 0.8661 ns |  5.35 |    0.15 |         - |          NA |
| MapMixedErrors                  | ShortRun   | 3              | 1           | 3           | 34.777 ns | 12.3001 ns | 0.6742 ns |  5.99 |    0.13 |         - |          NA |
| MapValidationError              | ShortRun   | 3              | 1           | 3           |  5.807 ns |  1.7634 ns | 0.0967 ns |  1.00 |    0.00 |         - |          NA |
