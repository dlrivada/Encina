```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.35 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 1,591.5 μs | 375.13 μs | 549.86 μs |  1.00 |    0.00 |      - |  17.71 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   786.5 μs |   7.53 μs |  10.80 μs |  0.54 |    0.15 | 3.9063 |  63.96 KB |        3.61 |
