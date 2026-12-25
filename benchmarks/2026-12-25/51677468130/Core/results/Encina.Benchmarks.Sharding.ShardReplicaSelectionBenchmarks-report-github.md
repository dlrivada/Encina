```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.78GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |-----------:|----------:|----------:|-----------:|------:|--------:|-----:|----------:|------------:|
| RoundRobin.SelectReplica       | DefaultJob | Default        | Default     | Default     |   7.603 ns | 0.0707 ns | 0.0662 ns |   7.587 ns |  1.00 |    0.00 |    1 |         - |          NA |
| Random.SelectReplica           | DefaultJob | Default        | Default     | Default     |  14.968 ns | 0.1172 ns | 0.1096 ns |  14.971 ns |  1.97 |    0.02 |    2 |         - |          NA |
| LeastLatency.SelectReplica     | DefaultJob | Default        | Default     | Default     | 105.504 ns | 0.2465 ns | 0.2058 ns | 105.549 ns | 13.88 |    0.12 |    4 |         - |          NA |
| LeastConnections.SelectReplica | DefaultJob | Default        | Default     | Default     | 105.571 ns | 0.7042 ns | 0.5880 ns | 105.282 ns | 13.89 |    0.14 |    4 |         - |          NA |
| WeightedRandom.SelectReplica   | DefaultJob | Default        | Default     | Default     |  70.069 ns | 0.3700 ns | 0.3280 ns |  70.001 ns |  9.22 |    0.09 |    3 |         - |          NA |
|                                |            |                |             |             |            |           |           |            |       |         |      |           |             |
| RoundRobin.SelectReplica       | MediumRun  | 15             | 2           | 10          |   7.092 ns | 0.1100 ns | 0.1612 ns |   7.187 ns |  1.00 |    0.00 |    1 |         - |          NA |
| Random.SelectReplica           | MediumRun  | 15             | 2           | 10          |  14.187 ns | 0.0497 ns | 0.0729 ns |  14.161 ns |  2.00 |    0.05 |    2 |         - |          NA |
| LeastLatency.SelectReplica     | MediumRun  | 15             | 2           | 10          | 106.198 ns | 0.3186 ns | 0.4466 ns | 106.055 ns | 14.98 |    0.34 |    4 |         - |          NA |
| LeastConnections.SelectReplica | MediumRun  | 15             | 2           | 10          | 106.298 ns | 0.3892 ns | 0.5826 ns | 106.305 ns | 15.00 |    0.34 |    4 |         - |          NA |
| WeightedRandom.SelectReplica   | MediumRun  | 15             | 2           | 10          |  64.490 ns | 1.1264 ns | 1.6859 ns |  64.356 ns |  9.10 |    0.31 |    3 |         - |          NA |
