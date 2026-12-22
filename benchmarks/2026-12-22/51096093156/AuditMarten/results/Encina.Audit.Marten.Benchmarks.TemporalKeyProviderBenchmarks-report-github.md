```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | PeriodCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------ |------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| GetOrCreateExistingKey | 12          |    95.87 ns |     4.812 ns |  0.264 ns |  0.97 |    0.02 |    2 | 0.0037 |      - |     312 B |        0.93 |
| IsKeyDestroyed         | 12          |    79.71 ns |     8.038 ns |  0.441 ns |  0.80 |    0.02 |    1 | 0.0019 |      - |     160 B |        0.48 |
| GetActiveKeysCount     | 12          | 2,128.11 ns |   150.616 ns |  8.256 ns | 21.42 |    0.41 |    3 | 0.0267 |      - |    2448 B |        7.29 |
| CreateNewKey           | 12          | 2,208.47 ns | 1,183.638 ns | 64.879 ns | 22.23 |    0.70 |    3 | 0.0076 | 0.0038 |     832 B |        2.48 |
| GetExistingKey         | 12          |    99.37 ns |    40.003 ns |  2.193 ns |  1.00 |    0.00 |    2 | 0.0039 |      - |     336 B |        1.00 |
