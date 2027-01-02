```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.32 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.486 ns |  0.0919 ns | 0.0050 ns |  0.62 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   7.283 ns |  1.6929 ns | 0.0928 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 578.858 ns | 36.3171 ns | 1.9907 ns | 79.48 |    0.91 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 677.611 ns | 42.7369 ns | 2.3426 ns | 93.04 |    1.06 | 0.0057 |     504 B |       12.60 |
