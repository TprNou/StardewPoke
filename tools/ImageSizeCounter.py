import os
from PIL import Image
from collections import Counter
from pathlib import Path
import argparse

def get_image_size(image_path):
    """获取图片尺寸，返回 (宽度, 高度) 元组"""
    try:
        with Image.open(image_path) as img:
            return img.size  # 返回 (width, height)
    except Exception as e:
        print(f"无法读取图片 {image_path}: {e}")
        return None

def collect_image_sizes(directory, extensions=None):
    """收集目录下所有图片的尺寸，并记录每个尺寸的示例文件"""
    if extensions is None:
        extensions = {'.jpg', '.jpeg', '.png', '.gif', '.bmp', '.tiff', '.webp'}
    
    size_counter = Counter()
    size_examples = {}  # 记录每个尺寸的示例文件路径
    total_images = 0
    processed_images = 0
    
    # 遍历目录
    for root, dirs, files in os.walk(directory):
        for file in files:
            file_path = Path(root) / file
            file_ext = file_path.suffix.lower()
            
            if file_ext in extensions:
                total_images += 1
                size = get_image_size(file_path)
                if size:
                    size_counter[size] += 1
                    processed_images += 1
                    # 如果该尺寸尚未记录示例，则保存当前文件路径
                    if size not in size_examples:
                        size_examples[size] = str(file_path)
    
    return size_counter, size_examples, total_images, processed_images

def print_size_statistics(size_counter, size_examples, total_images, processed_images):
    """打印尺寸统计结果，并输出每个尺寸的示例文件"""
    print(f"\n{'='*60}")
    print(f"图片尺寸统计报告")
    print(f"{'='*60}")
    print(f"扫描到的图片总数: {total_images}")
    print(f"成功处理的图片数: {processed_images}")
    print(f"处理失败的图片数: {total_images - processed_images}")
    print(f"{'='*60}")
    
    if not size_counter:
        print("未找到任何图片文件！")
        return
    
    # 按出现次数排序
    sorted_sizes = sorted(size_counter.items(), key=lambda x: x[1], reverse=True)
    
    print(f"\n尺寸分布（按出现频率排序）:")
    print(f"{'='*60}")
    print(f"{'尺寸（宽×高）':<20} {'数量':<10} {'百分比':<10} {'示例文件'}")
    print(f"{'-'*70}")
    
    for size, count in sorted_sizes:
        percentage = (count / processed_images) * 100
        example_file = size_examples.get(size, "N/A")  # 获取示例文件路径
        print(f"{size[0]}×{size[1]:<14} {count:<10} {percentage:.2f}%     {example_file}")
    
    print(f"{'='*60}")
    
    # 统计常见分辨率
    print(f"\n常见分辨率统计:")
    print(f"{'='*60}")
    
    # 定义常见分辨率
    common_resolutions = {
        'SD (标清)': [(640, 480), (720, 480), (720, 576)],
        'HD (高清)': [(1280, 720)],
        'Full HD': [(1920, 1080)],
        '2K': [(2560, 1440)],
        '4K': [(3840, 2160), (4096, 2160)],
        '正方形': [(1, 1)],  # 用于检测宽高比
    }
    
    for category, resolutions in common_resolutions.items():
        if category == '正方形':
            # 统计宽高比接近1:1的图片
            square_count = sum(count for size, count in size_counter.items() 
                             if abs(size[0] - size[1]) <= 2)  # 允许2像素误差
            if square_count > 0:
                percentage = (square_count / processed_images) * 100
                print(f"{category:<15} {square_count:<10} {percentage:.2f}%")
        else:
            for res in resolutions:
                if res in size_counter:
                    count = size_counter[res]
                    percentage = (count / processed_images) * 100
                    example_file = size_examples.get(res, "N/A")
                    print(f"{category} ({res[0]}×{res[1]})".ljust(25) + 
                          f"{count:<10} {percentage:.2f}%     {example_file}")
    
    # 统计尺寸范围
    print(f"\n尺寸范围统计:")
    print(f"{'='*60}")
    if size_counter:
        all_sizes = list(size_counter.keys())
        min_size = min(all_sizes, key=lambda x: x[0]*x[1])
        max_size = max(all_sizes, key=lambda x: x[0]*x[1])
        
        min_example = size_examples.get(min_size, "N/A")
        max_example = size_examples.get(max_size, "N/A")
        
        print(f"最小图片: {min_size[0]}×{min_size[1]} (面积: {min_size[0]*min_size[1]} 像素) - 示例: {min_example}")
        print(f"最大图片: {max_size[0]}×{max_size[1]} (面积: {max_size[0]*max_size[1]} 像素) - 示例: {max_example}")
    
    # 显示前10个最常见的尺寸
    print(f"\n最常见的10个尺寸:")
    print(f"{'='*60}")
    for i, (size, count) in enumerate(sorted_sizes[:10], 1):
        percentage = (count / processed_images) * 100
        example_file = size_examples.get(size, "N/A")
        print(f"{i:2}. {size[0]}×{size[1]:<14} {count:<6}张 ({percentage:.1f}%) - 示例: {example_file}")

def export_to_csv(size_counter, size_examples, filename='image_sizes.csv'):
    """将统计结果导出为CSV文件"""
    import csv
    
    sorted_sizes = sorted(size_counter.items(), key=lambda x: x[1], reverse=True)
    
    with open(filename, 'w', newline='', encoding='utf-8') as csvfile:
        writer = csv.writer(csvfile)
        writer.writerow(['宽度', '高度', '数量', '百分比', '示例文件'])
        
        total = sum(size_counter.values())
        for size, count in sorted_sizes:
            percentage = (count / total) * 100
            example_file = size_examples.get(size, "N/A")
            writer.writerow([size[0], size[1], count, f"{percentage:.2f}%", example_file])
    
    print(f"\n统计结果已导出到: {filename}")

def main():
    parser = argparse.ArgumentParser(description='统计目录下所有图片的尺寸分布')
    parser.add_argument('directory', nargs='?', default='.', 
                       help='要统计的目录路径（默认当前目录）')
    parser.add_argument('--ext', nargs='+', default=['.jpg', '.jpeg', '.png', '.gif', '.bmp'],
                       help='图片扩展名列表（默认: .jpg .jpeg .png .gif .bmp）')
    parser.add_argument('--export-csv', action='store_true',
                       help='导出结果为CSV文件')
    parser.add_argument('--csv-name', default='image_sizes.csv',
                       help='CSV文件名（默认: image_sizes.csv）')
    
    args = parser.parse_args()
    
    # 转换扩展名为小写并确保有点号
    extensions = {ext.lower() if ext.startswith('.') else f'.{ext.lower()}' 
                  for ext in args.ext}
    
    print(f"正在扫描目录: {os.path.abspath(args.directory)}")
    print(f"支持的图片格式: {', '.join(sorted(extensions))}")
    
    try:
        size_counter, size_examples, total_images, processed_images = collect_image_sizes(
            args.directory, extensions)
        
        print_size_statistics(size_counter, size_examples, total_images, processed_images)
        
        if args.export_csv and size_counter:
            export_to_csv(size_counter, size_examples, args.csv_name)
            
    except FileNotFoundError:
        print(f"错误: 目录 '{args.directory}' 不存在！")
    except Exception as e:
        print(f"程序执行出错: {e}")

if __name__ == "__main__":
    main()