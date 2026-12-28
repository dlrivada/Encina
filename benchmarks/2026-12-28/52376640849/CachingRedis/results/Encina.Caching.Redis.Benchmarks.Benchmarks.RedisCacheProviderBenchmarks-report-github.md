```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.96GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |----------:|-----------:|----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  87.99 μs |   0.985 μs |  1.095 μs |  0.92 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  86.60 μs |   0.791 μs |  0.847 μs |  0.90 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  95.90 μs |   0.462 μs |  0.494 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  89.19 μs |   0.903 μs |  0.967 μs |  0.93 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  95.74 μs |   0.733 μs |  0.785 μs |  1.00 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  96.88 μs |   0.682 μs |  0.730 μs |  1.01 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 199.96 μs |   1.115 μs |  1.193 μs |  2.09 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |            |           |       |         |           |             |
| ExistsAsync_False             | ShortRun   | Default         | 3              | 1           | 16           | 3           |  87.58 μs |   2.765 μs |  0.152 μs |  0.90 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | ShortRun   | Default         | 3              | 1           | 16           | 3           |  89.17 μs |  21.204 μs |  1.162 μs |  0.92 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | ShortRun   | Default         | 3              | 1           | 16           | 3           |  97.27 μs |  11.933 μs |  0.654 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | ShortRun   | Default         | 3              | 1           | 16           | 3           |  91.98 μs |   7.165 μs |  0.393 μs |  0.95 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | ShortRun   | Default         | 3              | 1           | 16           | 3           |  98.10 μs |   3.825 μs |  0.210 μs |  1.01 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | ShortRun   | Default         | 3              | 1           | 16           | 3           |  97.47 μs |   4.343 μs |  0.238 μs |  1.00 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | ShortRun   | Default         | 3              | 1           | 16           | 3           | 198.72 μs |  30.003 μs |  1.645 μs |  2.04 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |            |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 618.48 μs |  48.655 μs | 56.031 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 245.85 μs |  26.381 μs | 28.228 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 844.63 μs |  62.582 μs | 72.070 μs |     ? |       ? |    3848 B |           ? |
|                               |            |                 |                |             |              |             |           |            |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | ShortRun   | 1               | 3              | 1           | 1            | 3           | 666.91 μs | 974.698 μs | 53.426 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | ShortRun   | 1               | 3              | 1           | 1            | 3           | 252.49 μs | 184.339 μs | 10.104 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | ShortRun   | 1               | 3              | 1           | 1            | 3           | 741.89 μs |  85.049 μs |  4.662 μs |     ? |       ? |    3848 B |           ? |
