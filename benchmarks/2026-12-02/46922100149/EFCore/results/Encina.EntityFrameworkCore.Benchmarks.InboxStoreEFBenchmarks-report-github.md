```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.44 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   213.8 μs | 172.47 μs |  9.45 μs |  1.11 |    0.06 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 4,259.0 μs | 402.90 μs | 22.08 μs | 22.20 |    0.71 | 2190.35 KB |       68.85 |
| AddAsync                |   122.7 μs |  94.42 μs |  5.18 μs |  0.64 |    0.03 |   23.48 KB |        0.74 |
| GetMessageAsync         |   192.0 μs | 128.08 μs |  7.02 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
