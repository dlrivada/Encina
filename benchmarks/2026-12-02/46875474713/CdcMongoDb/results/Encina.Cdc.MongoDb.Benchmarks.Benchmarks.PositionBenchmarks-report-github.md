```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.84GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.76 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 127.385 ns | 26.348 ns | 1.4442 ns | 18.18 |    0.39 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   7.008 ns |  2.855 ns | 0.1565 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 632.236 ns | 85.661 ns | 4.6954 ns | 90.25 |    1.82 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 567.051 ns | 89.708 ns | 4.9172 ns | 80.95 |    1.67 | 0.0601 |    1008 B |       42.00 |
