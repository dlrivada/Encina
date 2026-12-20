```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.2 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean       | Error    | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |-----------:|---------:|----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   137.4 μs |  1.09 μs |   1.25 μs |  0.92 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   136.4 μs |  1.29 μs |   1.38 μs |  0.92 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   148.6 μs |  1.22 μs |   1.30 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   147.7 μs |  1.14 μs |   1.27 μs |  0.99 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   152.3 μs |  2.10 μs |   2.24 μs |  1.03 |    0.02 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   146.6 μs |  1.60 μs |   1.72 μs |  0.99 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   299.8 μs |  3.87 μs |   4.15 μs |  2.02 |    0.03 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |          |           |       |         |           |             |
| ExistsAsync_False             | MediumRun  | Default         | 15             | 2           | 16           | 10          |   138.2 μs |  1.30 μs |   1.87 μs |  0.92 |    0.02 |     520 B |        0.49 |
| ExistsAsync_True              | MediumRun  | Default         | 15             | 2           | 16           | 10          |   139.7 μs |  1.29 μs |   1.81 μs |  0.93 |    0.02 |     528 B |        0.50 |
| GetAsync_CacheHit             | MediumRun  | Default         | 15             | 2           | 16           | 10          |   150.5 μs |  1.29 μs |   1.89 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | MediumRun  | Default         | 15             | 2           | 16           | 10          |   144.9 μs |  1.64 μs |   2.41 μs |  0.96 |    0.02 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | MediumRun  | Default         | 15             | 2           | 16           | 10          |   149.4 μs |  1.06 μs |   1.49 μs |  0.99 |    0.02 |    1360 B |        1.28 |
| SetAsync                      | MediumRun  | Default         | 15             | 2           | 16           | 10          |   149.3 μs |  1.99 μs |   2.98 μs |  0.99 |    0.02 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | MediumRun  | Default         | 15             | 2           | 16           | 10          |   302.6 μs |  4.80 μs |   7.18 μs |  2.01 |    0.05 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |          |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   898.3 μs | 36.30 μs |  40.35 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   301.7 μs | 22.75 μs |  26.19 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 1,178.7 μs | 53.96 μs |  59.97 μs |     ? |       ? |    4176 B |           ? |
|                               |            |                 |                |             |              |             |            |          |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | MediumRun  | 1               | 15             | 2           | 1            | 10          |   918.3 μs | 39.84 μs |  59.63 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | MediumRun  | 1               | 15             | 2           | 1            | 10          |   364.9 μs | 96.23 μs | 141.05 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | MediumRun  | 1               | 15             | 2           | 1            | 10          | 1,198.7 μs | 45.74 μs |  65.60 μs |     ? |       ? |    3848 B |           ? |
