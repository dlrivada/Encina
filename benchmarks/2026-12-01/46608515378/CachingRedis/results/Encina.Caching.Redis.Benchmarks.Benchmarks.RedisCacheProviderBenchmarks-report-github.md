```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.81 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Job-NUBXJZ : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Job-ZDPOZY : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean       | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |-----------:|------------:|----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   208.4 μs |     0.97 μs |   1.08 μs |  0.92 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   209.8 μs |     0.90 μs |   0.93 μs |  0.92 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   227.3 μs |     1.10 μs |   1.18 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   213.7 μs |     2.25 μs |   2.40 μs |  0.94 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   228.3 μs |     0.93 μs |   1.03 μs |  1.00 |    0.01 |    1368 B |        1.29 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   230.1 μs |     0.77 μs |   0.83 μs |  1.01 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   461.0 μs |     1.27 μs |   1.41 μs |  2.03 |    0.01 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |             |           |       |         |           |             |
| ExistsAsync_False             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   210.7 μs |     9.31 μs |   0.51 μs |  0.90 |    0.04 |     520 B |        0.49 |
| ExistsAsync_True              | ShortRun   | Default         | 3              | 1           | 16           | 3           |   211.1 μs |    31.02 μs |   1.70 μs |  0.91 |    0.04 |     528 B |        0.50 |
| GetAsync_CacheHit             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   233.3 μs |   201.24 μs |  11.03 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | ShortRun   | Default         | 3              | 1           | 16           | 3           |   219.7 μs |   216.09 μs |  11.84 μs |  0.94 |    0.06 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | ShortRun   | Default         | 3              | 1           | 16           | 3           |   233.0 μs |   145.09 μs |   7.95 μs |  1.00 |    0.05 |    1368 B |        1.29 |
| SetAsync                      | ShortRun   | Default         | 3              | 1           | 16           | 3           |   235.7 μs |   198.14 μs |  10.86 μs |  1.01 |    0.06 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | ShortRun   | Default         | 3              | 1           | 16           | 3           |   467.4 μs |   383.16 μs |  21.00 μs |  2.01 |    0.11 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |             |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 1,006.4 μs |    29.54 μs |  32.84 μs |     ? |       ? |    3904 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   266.7 μs |    10.60 μs |  11.79 μs |     ? |       ? |    1512 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 1,600.7 μs |   282.65 μs | 302.43 μs |     ? |       ? |    3856 B |           ? |
|                               |            |                 |                |             |              |             |            |             |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | ShortRun   | 1               | 3              | 1           | 1            | 3           | 1,116.6 μs | 3,540.52 μs | 194.07 μs |     ? |       ? |    3904 B |           ? |
| RemoveAsync                   | ShortRun   | 1               | 3              | 1           | 1            | 3           |   257.0 μs |   451.68 μs |  24.76 μs |     ? |       ? |    1512 B |           ? |
| RemoveByPatternAsync          | ShortRun   | 1               | 3              | 1           | 1            | 3           | 1,365.9 μs |   595.04 μs |  32.62 μs |     ? |       ? |    4160 B |           ? |
