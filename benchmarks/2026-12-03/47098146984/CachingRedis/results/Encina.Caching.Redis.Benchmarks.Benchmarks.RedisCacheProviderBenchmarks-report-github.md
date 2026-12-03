```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean       | Error        | StdDev    | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |-----------:|-------------:|----------:|-----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   151.8 μs |      2.13 μs |   2.28 μs |   152.2 μs |  0.91 |    0.03 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   157.5 μs |      3.17 μs |   3.52 μs |   158.0 μs |  0.95 |    0.03 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   166.7 μs |      3.89 μs |   4.32 μs |   165.6 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   164.2 μs |      3.68 μs |   4.23 μs |   164.2 μs |  0.99 |    0.03 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   167.2 μs |      5.21 μs |   5.79 μs |   167.1 μs |  1.00 |    0.04 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   168.6 μs |      4.65 μs |   5.17 μs |   167.6 μs |  1.01 |    0.04 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   340.6 μs |     12.01 μs |  13.35 μs |   340.0 μs |  2.04 |    0.09 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |              |           |            |       |         |           |             |
| ExistsAsync_False             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   158.6 μs |      9.42 μs |   0.52 μs |   158.7 μs |  0.97 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | ShortRun   | Default         | 3              | 1           | 16           | 3           |   159.1 μs |     41.58 μs |   2.28 μs |   159.6 μs |  0.97 |    0.02 |     528 B |        0.50 |
| GetAsync_CacheHit             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   163.6 μs |     43.76 μs |   2.40 μs |   162.8 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | ShortRun   | Default         | 3              | 1           | 16           | 3           |   159.5 μs |    107.47 μs |   5.89 μs |   162.4 μs |  0.97 |    0.03 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | ShortRun   | Default         | 3              | 1           | 16           | 3           |   171.6 μs |      5.76 μs |   0.32 μs |   171.7 μs |  1.05 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | ShortRun   | Default         | 3              | 1           | 16           | 3           |   169.5 μs |     79.99 μs |   4.38 μs |   169.4 μs |  1.04 |    0.03 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | ShortRun   | Default         | 3              | 1           | 16           | 3           |   339.9 μs |     17.67 μs |   0.97 μs |   340.4 μs |  2.08 |    0.03 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |              |           |            |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 1,020.9 μs |     38.06 μs |  42.30 μs | 1,020.6 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   328.5 μs |     39.72 μs |  44.15 μs |   336.4 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 1,208.6 μs |    114.52 μs | 131.88 μs | 1,176.0 μs |     ? |       ? |    3848 B |           ? |
|                               |            |                 |                |             |              |             |            |              |           |            |       |         |           |             |
| GetOrSetAsync_CacheMiss       | ShortRun   | 1               | 3              | 1           | 1            | 3           | 1,008.0 μs |    712.31 μs |  39.04 μs | 1,011.9 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | ShortRun   | 1               | 3              | 1           | 1            | 3           | 1,000.1 μs | 16,591.32 μs | 909.43 μs |   512.9 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | ShortRun   | 1               | 3              | 1           | 1            | 3           | 1,456.9 μs |    443.94 μs |  24.33 μs | 1,455.5 μs |     ? |       ? |    4632 B |           ? |
