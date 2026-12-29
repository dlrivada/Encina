```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.03GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.271 ns |   0.4850 ns |  0.0266 ns |   0.59 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   5.547 ns |   1.6388 ns |  0.0898 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 481.214 ns | 236.8383 ns | 12.9819 ns |  86.77 |    2.37 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 664.167 ns |  32.7306 ns |  1.7941 ns | 119.76 |    1.72 | 0.0296 |     504 B |       12.60 |
