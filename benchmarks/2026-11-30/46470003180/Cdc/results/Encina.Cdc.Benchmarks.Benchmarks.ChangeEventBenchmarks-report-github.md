```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.7 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreateChangeEvent          | 18.967 ns | 14.2588 ns | 0.7816 ns |  0.52 |    0.02 | 0.0016 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.951 ns |  0.1925 ns | 0.0106 ns |  0.08 |    0.00 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 10.640 ns |  5.5815 ns | 0.3059 ns |  0.29 |    0.01 | 0.0007 |      56 B |        1.00 |
| CreateChangeMetadata       | 36.280 ns | 12.0682 ns | 0.6615 ns |  1.00 |    0.00 | 0.0007 |      56 B |        1.00 |
