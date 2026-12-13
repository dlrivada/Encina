```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.35 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |----------:|----------:|----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  98.02 μs |  1.194 μs |  1.328 μs |  0.95 |    0.02 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  93.32 μs |  1.245 μs |  1.332 μs |  0.91 |    0.02 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 102.91 μs |  1.348 μs |  1.552 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |  92.60 μs |  1.455 μs |  1.617 μs |  0.90 |    0.02 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 105.76 μs |  1.182 μs |  1.265 μs |  1.03 |    0.02 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 110.99 μs |  1.898 μs |  2.186 μs |  1.08 |    0.03 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           | 221.65 μs |  1.933 μs |  2.148 μs |  2.15 |    0.04 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |           |           |       |         |           |             |
| ExistsAsync_False             | MediumRun  | Default         | 15             | 2           | 16           | 10          |  94.28 μs |  1.265 μs |  1.893 μs |  0.94 |    0.03 |     520 B |        0.49 |
| ExistsAsync_True              | MediumRun  | Default         | 15             | 2           | 16           | 10          |  93.25 μs |  0.870 μs |  1.248 μs |  0.93 |    0.02 |     528 B |        0.50 |
| GetAsync_CacheHit             | MediumRun  | Default         | 15             | 2           | 16           | 10          | 100.57 μs |  1.517 μs |  2.270 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | MediumRun  | Default         | 15             | 2           | 16           | 10          |  96.10 μs |  1.879 μs |  2.755 μs |  0.96 |    0.03 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | MediumRun  | Default         | 15             | 2           | 16           | 10          | 106.88 μs |  1.200 μs |  1.760 μs |  1.06 |    0.03 |    1360 B |        1.28 |
| SetAsync                      | MediumRun  | Default         | 15             | 2           | 16           | 10          | 114.48 μs |  2.027 μs |  3.034 μs |  1.14 |    0.04 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | MediumRun  | Default         | 15             | 2           | 16           | 10          | 225.47 μs |  1.982 μs |  2.967 μs |  2.24 |    0.06 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |           |           |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 649.79 μs | 40.913 μs | 47.115 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 209.39 μs | 23.188 μs | 26.704 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 809.30 μs | 44.133 μs | 47.222 μs |     ? |       ? |    3848 B |           ? |
|                               |            |                 |                |             |              |             |           |           |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | MediumRun  | 1               | 15             | 2           | 1            | 10          | 645.11 μs | 31.069 μs | 45.540 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | MediumRun  | 1               | 15             | 2           | 1            | 10          | 205.01 μs | 17.835 μs | 26.694 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | MediumRun  | 1               | 15             | 2           | 1            | 10          | 813.16 μs | 41.053 μs | 60.175 μs |     ? |       ? |    3848 B |           ? |
