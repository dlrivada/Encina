```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.46 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   357.5 μs | 1,267.3 μs | 69.47 μs |  1.59 |    0.40 |   34.19 KB |        1.07 |
| GetExpiredMessagesAsync | 4,993.6 μs |   931.2 μs | 51.04 μs | 22.25 |    4.14 | 2197.47 KB |       68.79 |
| AddAsync                |   225.6 μs |   562.9 μs | 30.85 μs |  1.01 |    0.22 |   23.56 KB |        0.74 |
| GetMessageAsync         |   231.6 μs |   928.7 μs | 50.91 μs |  1.00 |    0.00 |   31.95 KB |        1.00 |
