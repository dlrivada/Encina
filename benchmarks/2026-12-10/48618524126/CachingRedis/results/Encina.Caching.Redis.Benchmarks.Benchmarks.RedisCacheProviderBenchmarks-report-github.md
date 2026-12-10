```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.39 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-ZDPOZY : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean       | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |-----------:|------------:|----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   134.4 μs |     0.90 μs |   1.03 μs |  0.91 |    0.01 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   136.1 μs |     1.06 μs |   1.18 μs |  0.92 |    0.01 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   147.3 μs |     1.07 μs |   1.19 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   138.5 μs |     1.60 μs |   1.78 μs |  0.94 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   147.4 μs |     0.92 μs |   1.02 μs |  1.00 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   146.7 μs |     0.90 μs |   0.97 μs |  1.00 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   295.3 μs |     2.05 μs |   2.11 μs |  2.01 |    0.02 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |             |           |       |         |           |             |
| ExistsAsync_False             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   136.4 μs |     9.65 μs |   0.53 μs |  0.94 |    0.00 |     520 B |        0.49 |
| ExistsAsync_True              | ShortRun   | Default         | 3              | 1           | 16           | 3           |   136.1 μs |     5.54 μs |   0.30 μs |  0.93 |    0.00 |     528 B |        0.50 |
| GetAsync_CacheHit             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   145.9 μs |     6.54 μs |   0.36 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | ShortRun   | Default         | 3              | 1           | 16           | 3           |   137.2 μs |    13.54 μs |   0.74 μs |  0.94 |    0.00 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | ShortRun   | Default         | 3              | 1           | 16           | 3           |   147.0 μs |    10.18 μs |   0.56 μs |  1.01 |    0.00 |    1360 B |        1.28 |
| SetAsync                      | ShortRun   | Default         | 3              | 1           | 16           | 3           |   147.5 μs |    15.78 μs |   0.86 μs |  1.01 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | ShortRun   | Default         | 3              | 1           | 16           | 3           |   293.3 μs |    20.70 μs |   1.13 μs |  2.01 |    0.01 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |             |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   697.4 μs |    16.38 μs |  18.86 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   210.8 μs |    10.58 μs |  11.76 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   960.9 μs |    33.36 μs |  37.08 μs |     ? |       ? |    3848 B |           ? |
|                               |            |                 |                |             |              |             |            |             |           |       |         |           |             |
| GetOrSetAsync_CacheMiss       | ShortRun   | 1               | 3              | 1           | 1            | 3           |   722.2 μs |   981.57 μs |  53.80 μs |     ? |       ? |    4376 B |           ? |
| RemoveAsync                   | ShortRun   | 1               | 3              | 1           | 1            | 3           |   217.3 μs |   315.05 μs |  17.27 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | ShortRun   | 1               | 3              | 1           | 1            | 3           | 1,058.8 μs | 4,364.72 μs | 239.24 μs |     ? |       ? |    4176 B |           ? |
