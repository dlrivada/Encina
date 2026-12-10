```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-NUBXJZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-ZDPOZY : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                        | Job        | InvocationCount | IterationCount | LaunchCount | UnrollFactor | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |----------- |---------------- |--------------- |------------ |------------- |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| ExistsAsync_False             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   213.5 μs |      0.77 μs |     0.82 μs |   213.6 μs |  0.94 |    0.00 |     520 B |        0.49 |
| ExistsAsync_True              | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   213.8 μs |      0.80 μs |     0.86 μs |   213.9 μs |  0.94 |    0.00 |     528 B |        0.50 |
| GetAsync_CacheHit             | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   226.9 μs |      0.71 μs |     0.76 μs |   226.9 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   217.5 μs |      1.45 μs |     1.56 μs |   217.1 μs |  0.96 |    0.01 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   230.3 μs |      1.68 μs |     1.87 μs |   229.9 μs |  1.02 |    0.01 |    1360 B |        1.28 |
| SetAsync                      | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   227.1 μs |      0.83 μs |     0.89 μs |   227.0 μs |  1.00 |    0.01 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | Job-NUBXJZ | Default         | 20             | Default     | 16           | 5           |   455.6 μs |      2.75 μs |     3.06 μs |   455.5 μs |  2.01 |    0.01 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |              |             |            |       |         |           |             |
| ExistsAsync_False             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   219.6 μs |    183.32 μs |    10.05 μs |   215.4 μs |  0.93 |    0.05 |     520 B |        0.49 |
| ExistsAsync_True              | ShortRun   | Default         | 3              | 1           | 16           | 3           |   219.2 μs |    199.37 μs |    10.93 μs |   213.4 μs |  0.93 |    0.05 |     528 B |        0.50 |
| GetAsync_CacheHit             | ShortRun   | Default         | 3              | 1           | 16           | 3           |   235.9 μs |    165.97 μs |     9.10 μs |   232.6 μs |  1.00 |    0.00 |    1064 B |        1.00 |
| GetAsync_CacheMiss            | ShortRun   | Default         | 3              | 1           | 16           | 3           |   222.9 μs |    196.17 μs |    10.75 μs |   216.8 μs |  0.95 |    0.05 |     576 B |        0.54 |
| GetOrSetAsync_CacheHit        | ShortRun   | Default         | 3              | 1           | 16           | 3           |   233.3 μs |    163.94 μs |     8.99 μs |   228.8 μs |  0.99 |    0.05 |    1360 B |        1.28 |
| SetAsync                      | ShortRun   | Default         | 3              | 1           | 16           | 3           |   236.4 μs |    191.81 μs |    10.51 μs |   231.0 μs |  1.00 |    0.05 |     808 B |        0.76 |
| SetWithSlidingExpirationAsync | ShortRun   | Default         | 3              | 1           | 16           | 3           |   470.3 μs |    355.32 μs |    19.48 μs |   460.6 μs |  2.00 |    0.10 |    1432 B |        1.35 |
|                               |            |                 |                |             |              |             |            |              |             |            |       |         |           |             |
| GetOrSetAsync_CacheMiss       | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 1,005.7 μs |     28.55 μs |    32.88 μs |   994.3 μs |     ? |       ? |    3888 B |           ? |
| RemoveAsync                   | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           |   342.9 μs |     68.47 μs |    70.32 μs |   319.0 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | Job-ZDPOZY | 1               | 20             | Default     | 1            | 5           | 1,641.3 μs |    268.14 μs |   286.91 μs | 1,521.0 μs |     ? |       ? |    3848 B |           ? |
|                               |            |                 |                |             |              |             |            |              |             |            |       |         |           |             |
| GetOrSetAsync_CacheMiss       | ShortRun   | 1               | 3              | 1           | 1            | 3           | 1,034.5 μs |    594.01 μs |    32.56 μs | 1,050.7 μs |     ? |       ? |    3920 B |           ? |
| RemoveAsync                   | ShortRun   | 1               | 3              | 1           | 1            | 3           |   379.8 μs |  3,438.72 μs |   188.49 μs |   276.0 μs |     ? |       ? |    1504 B |           ? |
| RemoveByPatternAsync          | ShortRun   | 1               | 3              | 1           | 1            | 3           | 2,608.2 μs | 22,425.73 μs | 1,229.23 μs | 1,898.8 μs |     ? |       ? |    4176 B |           ? |
