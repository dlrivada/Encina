```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.06 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |----------:|----------:|----------:|----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  96.77 μs |  1.077 μs |  1.240 μs |  96.77 μs |  0.94 |    0.02 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  97.27 μs |  0.844 μs |  0.903 μs |  97.30 μs |  0.95 |    0.02 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 102.46 μs |  1.553 μs |  1.726 μs | 101.83 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  97.23 μs |  0.534 μs |  0.549 μs |  97.02 μs |  0.95 |    0.02 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 102.69 μs |  1.007 μs |  1.119 μs | 102.59 μs |  1.00 |    0.02 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 108.54 μs |  1.215 μs |  1.300 μs | 109.01 μs |  1.06 |    0.02 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 203.31 μs |  1.821 μs |  1.948 μs | 203.10 μs |  1.98 |    0.04 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |           |           |           |       |         |           |             |
| ExistsAsync_False             | MediumRun  | Default         | 15             | 2           | 16           | 10          | 101.31 μs |  2.967 μs |  4.256 μs |  98.28 μs |  1.00 |    0.04 |     520 B |        0.49 |
| ExistsAsync_True              | MediumRun  | Default         | 15             | 2           | 16           | 10          |  97.10 μs |  0.568 μs |  0.815 μs |  96.93 μs |  0.96 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | MediumRun  | Default         | 15             | 2           | 16           | 10          | 101.44 μs |  0.607 μs |  0.889 μs | 101.35 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | MediumRun  | Default         | 15             | 2           | 16           | 10          |  97.74 μs |  0.744 μs |  1.091 μs |  97.68 μs |  0.96 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | MediumRun  | Default         | 15             | 2           | 16           | 10          | 102.44 μs |  0.580 μs |  0.793 μs | 102.37 μs |  1.01 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | MediumRun  | Default         | 15             | 2           | 16           | 10          | 101.72 μs |  1.006 μs |  1.443 μs | 101.49 μs |  1.00 |    0.02 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | MediumRun  | Default         | 15             | 2           | 16           | 10          | 202.88 μs |  1.518 μs |  2.177 μs | 202.63 μs |  2.00 |    0.03 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |           |           |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 548.18 μs | 20.335 μs | 22.602 μs | 546.20 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 172.17 μs | 18.356 μs | 21.138 μs | 175.75 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 839.83 μs | 67.514 μs | 69.332 μs | 856.64 μs |     ? |       ? |    3848 B |           ? |
|                               |            |                 |                |             |              |             |           |           |           |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | MediumRun  | 1               | 15             | 2           | 1            | 10          | 543.33 μs | 31.799 μs | 46.611 μs | 539.83 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | MediumRun  | 1               | 15             | 2           | 1            | 10          | 144.44 μs |  9.744 μs | 13.975 μs | 146.26 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | MediumRun  | 1               | 15             | 2           | 1            | 10          | 739.04 μs | 33.953 μs | 47.597 μs | 736.60 μs |     ? |       ? |    3848 B |           ? |
