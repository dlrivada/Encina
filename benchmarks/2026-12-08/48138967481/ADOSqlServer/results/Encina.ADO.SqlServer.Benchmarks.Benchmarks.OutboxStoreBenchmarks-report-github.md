```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error       | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|------------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| AddAsync_Single                  | 912.7 μs | 1,184.78 μs | 64.94 μs |  1.00 |    0.00 | 0.9766 |      - |  17.66 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 882.5 μs |    91.53 μs |  5.02 μs |  0.97 |    0.06 | 6.8359 | 0.9766 | 125.64 KB |        7.12 |
