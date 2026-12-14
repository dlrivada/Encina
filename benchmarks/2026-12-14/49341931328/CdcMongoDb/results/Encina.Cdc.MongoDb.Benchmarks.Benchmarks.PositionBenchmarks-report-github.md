```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.58 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 105.103 ns |  32.2192 ns | 1.7660 ns | 17.41 |    0.25 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.036 ns |   0.0857 ns | 0.0047 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 450.661 ns | 126.3705 ns | 6.9268 ns | 74.67 |    1.00 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 415.312 ns |  66.1788 ns | 3.6275 ns | 68.81 |    0.52 | 0.0601 |    1008 B |       42.00 |
