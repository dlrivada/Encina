```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 1,296.2 μs | 11,705.7 μs | 641.63 μs |  1.00 |    0.00 |      - |  17.78 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   775.1 μs |    239.7 μs |  13.14 μs |  0.69 |    0.26 | 3.9063 |  63.96 KB |        3.60 |
