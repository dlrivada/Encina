```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  DefaultJob : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                                    | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|----------:|------------:|
| &#39;LeastConnections.AcquireReplica (lease)&#39; | DefaultJob | Default        | Default     | Default     | 236.646 ns |  1.5564 ns | 1.4559 ns | 46.30 |    1.09 |    4 | 0.0019 |      32 B |          NA |
| LeastConnections.SelectReplica            | DefaultJob | Default        | Default     | Default     | 185.076 ns |  0.6075 ns | 0.5385 ns | 36.21 |    0.83 |    3 | 0.0019 |      32 B |          NA |
| Random.SelectReplica                      | DefaultJob | Default        | Default     | Default     |  11.048 ns |  0.0764 ns | 0.0638 ns |  2.16 |    0.05 |    2 |      - |         - |          NA |
| RoundRobin.SelectReplica                  | DefaultJob | Default        | Default     | Default     |   5.114 ns |  0.0989 ns | 0.1178 ns |  1.00 |    0.00 |    1 |      - |         - |          NA |
|                                           |            |                |             |             |            |            |           |       |         |      |        |           |             |
| &#39;LeastConnections.AcquireReplica (lease)&#39; | ShortRun   | 3              | 1           | 3           | 233.527 ns | 18.2702 ns | 1.0015 ns | 46.75 |    0.17 |    4 | 0.0019 |      32 B |          NA |
| LeastConnections.SelectReplica            | ShortRun   | 3              | 1           | 3           | 187.072 ns |  9.4074 ns | 0.5157 ns | 37.45 |    0.09 |    3 | 0.0019 |      32 B |          NA |
| Random.SelectReplica                      | ShortRun   | 3              | 1           | 3           |  11.582 ns |  0.2214 ns | 0.0121 ns |  2.32 |    0.00 |    2 |      - |         - |          NA |
| RoundRobin.SelectReplica                  | ShortRun   | 3              | 1           | 3           |   4.995 ns |  0.0177 ns | 0.0010 ns |  1.00 |    0.00 |    1 |      - |         - |          NA |
