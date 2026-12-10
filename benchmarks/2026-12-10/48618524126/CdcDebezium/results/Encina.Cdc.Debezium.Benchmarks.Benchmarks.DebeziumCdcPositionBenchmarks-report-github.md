```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.360 ns |  0.4281 ns | 0.0235 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 47.838 ns | 12.1668 ns | 0.6669 ns |  6.50 |    0.08 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 40.073 ns |  5.1616 ns | 0.2829 ns |  5.44 |    0.04 | 0.0091 |     152 B |        6.33 |
