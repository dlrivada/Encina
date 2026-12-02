```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.74 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 103.043 ns | 41.773 ns | 2.2897 ns | 17.14 |    0.38 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.012 ns |  1.379 ns | 0.0756 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 478.100 ns | 31.989 ns | 1.7534 ns | 79.54 |    0.91 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 443.383 ns | 48.918 ns | 2.6814 ns | 73.76 |    0.90 | 0.0601 |    1008 B |       42.00 |
