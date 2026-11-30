```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.81 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Job-NUBXJZ : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Job-ZDPOZY : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean       | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |-----------:|------------:|----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   175.9 μs |     1.38 μs |   1.59 μs |  0.89 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   176.9 μs |     1.33 μs |   1.48 μs |  0.89 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   197.7 μs |     1.21 μs |   1.29 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   180.6 μs |     1.78 μs |   1.98 μs |  0.91 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   198.6 μs |     1.35 μs |   1.44 μs |  1.00 |    0.01 |    1368 B |        1.29 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   198.0 μs |     2.12 μs |   2.27 μs |  1.00 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   398.0 μs |     1.96 μs |   2.10 μs |  2.01 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |             |           |       |         |           |             |
| ExistsAsync_False             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   176.3 μs |    26.61 μs |   1.46 μs |  0.90 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | ShortRun   | Default         | 3              | 1           | 16           | 3           |   178.1 μs |    27.76 μs |   1.52 μs |  0.91 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   196.3 μs |    21.51 μs |   1.18 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | ShortRun   | Default         | 3              | 1           | 16           | 3           |   182.3 μs |     9.09 μs |   0.50 μs |  0.93 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | ShortRun   | Default         | 3              | 1           | 16           | 3           |   197.2 μs |    34.48 μs |   1.89 μs |  1.00 |    0.01 |    1368 B |        1.29 |
| SetAsync                      | ShortRun   | Default         | 3              | 1           | 16           | 3           |   198.7 μs |    19.75 μs |   1.08 μs |  1.01 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | ShortRun   | Default         | 3              | 1           | 16           | 3           |   407.0 μs |   194.00 μs |  10.63 μs |  2.07 |    0.05 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |             |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   934.7 μs |    31.83 μs |  36.66 μs |     ? |       ? |    3904 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   262.6 μs |    17.14 μs |  19.73 μs |     ? |       ? |    1512 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 1,534.9 μs |   362.26 μs | 402.65 μs |     ? |       ? |    4136 B |           ? |
|                               |            |                 |                |             |              |             |            |             |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | ShortRun   | 1               | 3              | 1           | 1            | 3           |   947.9 μs | 1,241.34 μs |  68.04 μs |     ? |       ? |    3904 B |           ? |
| RemoveAsync                   | ShortRun   | 1               | 3              | 1           | 1            | 3           |   273.2 μs |   374.91 μs |  20.55 μs |     ? |       ? |    1512 B |           ? |
| RemoveByPatternAsync          | ShortRun   | 1               | 3              | 1           | 1            | 3           | 1,808.9 μs | 6,628.17 μs | 363.31 μs |     ? |       ? |    4160 B |           ? |
