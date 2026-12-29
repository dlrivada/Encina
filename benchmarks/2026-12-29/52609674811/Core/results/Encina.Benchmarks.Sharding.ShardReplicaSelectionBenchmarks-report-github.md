```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| RoundRobin.SelectReplica       | DefaultJob | Default        | Default     | Default     |  7.772 ns |  0.1474 ns | 0.1754 ns |  7.714 ns |  1.00 |    0.00 |    1 |         - |          NA |
| Random.SelectReplica           | DefaultJob | Default        | Default     | Default     | 12.372 ns |  0.1928 ns | 0.2825 ns | 12.299 ns |  1.59 |    0.05 |    2 |         - |          NA |
| LeastLatency.SelectReplica     | DefaultJob | Default        | Default     | Default     | 82.569 ns |  1.6402 ns | 3.9297 ns | 80.345 ns | 10.63 |    0.55 |    4 |         - |          NA |
| LeastConnections.SelectReplica | DefaultJob | Default        | Default     | Default     | 87.373 ns |  0.1213 ns | 0.1075 ns | 87.380 ns | 11.25 |    0.24 |    4 |         - |          NA |
| WeightedRandom.SelectReplica   | DefaultJob | Default        | Default     | Default     | 58.920 ns |  0.8609 ns | 1.2885 ns | 58.320 ns |  7.58 |    0.23 |    3 |         - |          NA |
|                                |            |                |             |             |           |            |           |           |       |         |      |           |             |
| RoundRobin.SelectReplica       | ShortRun   | 3              | 1           | 3           |  7.747 ns |  0.5594 ns | 0.0307 ns |  7.746 ns |  1.00 |    0.00 |    1 |         - |          NA |
| Random.SelectReplica           | ShortRun   | 3              | 1           | 3           | 11.397 ns |  9.7580 ns | 0.5349 ns | 11.090 ns |  1.47 |    0.06 |    2 |         - |          NA |
| LeastLatency.SelectReplica     | ShortRun   | 3              | 1           | 3           | 77.367 ns | 30.4410 ns | 1.6686 ns | 77.325 ns |  9.99 |    0.19 |    4 |         - |          NA |
| LeastConnections.SelectReplica | ShortRun   | 3              | 1           | 3           | 84.484 ns |  1.0113 ns | 0.0554 ns | 84.507 ns | 10.90 |    0.04 |    4 |         - |          NA |
| WeightedRandom.SelectReplica   | ShortRun   | 3              | 1           | 3           | 58.622 ns | 28.3585 ns | 1.5544 ns | 59.500 ns |  7.57 |    0.18 |    3 |         - |          NA |
