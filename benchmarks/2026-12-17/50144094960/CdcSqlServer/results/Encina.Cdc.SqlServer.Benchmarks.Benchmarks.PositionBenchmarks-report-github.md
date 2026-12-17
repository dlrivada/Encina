```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.72 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.409 ns | 0.0712 ns | 0.0039 ns |  0.45 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 5.391 ns | 0.5181 ns | 0.0284 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 7.459 ns | 0.7654 ns | 0.0420 ns |  1.38 |    0.01 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 6.291 ns | 4.8880 ns | 0.2679 ns |  1.17 |    0.04 | 0.0004 |      32 B |        1.33 |
