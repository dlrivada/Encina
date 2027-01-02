```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreateChangeEvent          | 19.773 ns | 10.5857 ns | 0.5802 ns |  0.58 |    0.02 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.929 ns |  0.4252 ns | 0.0233 ns |  0.09 |    0.00 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 11.544 ns |  8.4000 ns | 0.4604 ns |  0.34 |    0.01 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 34.185 ns |  4.9694 ns | 0.2724 ns |  1.00 |    0.00 | 0.0007 |      56 B |        1.00 |
