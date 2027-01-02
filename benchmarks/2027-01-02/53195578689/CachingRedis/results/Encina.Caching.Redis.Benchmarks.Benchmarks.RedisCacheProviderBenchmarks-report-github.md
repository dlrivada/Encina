```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean       | Error       | StdDev    | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |-----------:|------------:|----------:|-----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   135.4 μs |     1.29 μs |   1.49 μs |   135.2 μs |  0.94 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   134.2 μs |     0.96 μs |   0.99 μs |   134.1 μs |  0.93 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   143.7 μs |     0.98 μs |   1.05 μs |   143.8 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   138.0 μs |     1.05 μs |   1.16 μs |   137.8 μs |  0.96 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   147.5 μs |     1.63 μs |   1.74 μs |   147.5 μs |  1.03 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   149.1 μs |     1.03 μs |   1.15 μs |   149.1 μs |  1.04 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   293.8 μs |     1.26 μs |   1.40 μs |   293.8 μs |  2.04 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |             |           |            |       |         |           |             |
| ExistsAsync_False             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   135.9 μs |    26.56 μs |   1.46 μs |   135.2 μs |  0.92 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | ShortRun   | Default         | 3              | 1           | 16           | 3           |   133.8 μs |     4.66 μs |   0.26 μs |   133.7 μs |  0.90 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   148.1 μs |    27.76 μs |   1.52 μs |   148.8 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | ShortRun   | Default         | 3              | 1           | 16           | 3           |   136.5 μs |    13.13 μs |   0.72 μs |   136.6 μs |  0.92 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | ShortRun   | Default         | 3              | 1           | 16           | 3           |   145.3 μs |    10.59 μs |   0.58 μs |   145.3 μs |  0.98 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | ShortRun   | Default         | 3              | 1           | 16           | 3           |   145.6 μs |    22.43 μs |   1.23 μs |   146.2 μs |  0.98 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | ShortRun   | Default         | 3              | 1           | 16           | 3           |   289.7 μs |    16.46 μs |   0.90 μs |   290.2 μs |  1.96 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |             |           |            |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   910.1 μs |    65.42 μs |  75.34 μs |   900.9 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   282.3 μs |    22.02 μs |  24.48 μs |   282.8 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 1,171.8 μs |    66.67 μs |  76.78 μs | 1,173.1 μs |     ? |       ? |    4176 B |           ? |
|                               |            |                 |                |             |              |             |            |             |           |            |       |         |           |             |
| GetOrSetAsync_CacheMiss       | ShortRun   | 1               | 3              | 1           | 1            | 3           |   933.7 μs | 1,530.60 μs |  83.90 μs |   889.3 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | ShortRun   | 1               | 3              | 1           | 1            | 3           |   523.6 μs | 8,274.31 μs | 453.54 μs |   268.7 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | ShortRun   | 1               | 3              | 1           | 1            | 3           | 1,202.2 μs | 1,546.42 μs |  84.76 μs | 1,158.6 μs |     ? |       ? |    4632 B |           ? |
