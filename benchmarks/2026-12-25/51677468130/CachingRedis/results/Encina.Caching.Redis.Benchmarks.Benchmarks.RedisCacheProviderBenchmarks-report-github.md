```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.03GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.64 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  87.14 μs |  0.861 μs |  0.957 μs |  0.92 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  87.30 μs |  0.924 μs |  1.027 μs |  0.92 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  94.72 μs |  0.746 μs |  0.829 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  89.94 μs |  0.590 μs |  0.656 μs |  0.95 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  96.69 μs |  0.385 μs |  0.428 μs |  1.02 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  96.79 μs |  0.624 μs |  0.694 μs |  1.02 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 198.76 μs |  1.006 μs |  1.118 μs |  2.10 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |           |           |       |         |           |             |
| ExistsAsync_False             | MediumRun  | Default         | 15             | 2           | 16           | 10          |  88.26 μs |  0.690 μs |  1.032 μs |  0.94 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | MediumRun  | Default         | 15             | 2           | 16           | 10          |  88.65 μs |  0.647 μs |  0.968 μs |  0.94 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | MediumRun  | Default         | 15             | 2           | 16           | 10          |  94.39 μs |  0.530 μs |  0.760 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | MediumRun  | Default         | 15             | 2           | 16           | 10          |  89.00 μs |  0.618 μs |  0.906 μs |  0.94 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | MediumRun  | Default         | 15             | 2           | 16           | 10          |  96.83 μs |  0.852 μs |  1.248 μs |  1.03 |    0.02 |    1360 B |        1.28 |
| SetAsync                      | MediumRun  | Default         | 15             | 2           | 16           | 10          |  96.47 μs |  0.376 μs |  0.563 μs |  1.02 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | MediumRun  | Default         | 15             | 2           | 16           | 10          | 196.13 μs |  1.011 μs |  1.513 μs |  2.08 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |           |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 622.96 μs | 37.918 μs | 42.146 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 226.05 μs | 15.624 μs | 17.993 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 791.35 μs | 71.289 μs | 82.097 μs |     ? |       ? |    3848 B |           ? |
|                               |            |                 |                |             |              |             |           |           |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | MediumRun  | 1               | 15             | 2           | 1            | 10          | 634.13 μs | 36.714 μs | 54.952 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | MediumRun  | 1               | 15             | 2           | 1            | 10          | 206.13 μs | 15.181 μs | 22.252 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | MediumRun  | 1               | 15             | 2           | 1            | 10          | 773.62 μs | 42.532 μs | 62.343 μs |     ? |       ? |    3848 B |           ? |
